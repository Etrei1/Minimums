using System.Globalization;
using Avalonia.Controls;

namespace Minimum;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        // При изменении формулы, границ, точности или метода очищаем прежний результат.
        foreach (var box in new[] { FormulaInput, LeftInput, RightInput, PrecisionInput })
            box.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) ClearResults(); };
        GoldenMethod.IsCheckedChanged += (_, _) => ClearResults();
        Calculate.Click += (_, _) => Run();
        Run();
    }

    private void ClearResults()
    {
        FormulaError.IsVisible = InputError.IsVisible = false;
        foreach (var box in new[] { FormulaInput, LeftInput, RightInput, PrecisionInput })
            box.Classes.Remove("invalid");
        PlotFormula.Text = "f(x)";
        ResultX.Text = ResultY.Text = Steps.Text = "—";
        ResultX.SetValue(ToolTip.TipProperty, null);
        ResultY.SetValue(ToolTip.TipProperty, null);
        Chart.Clear();
    }

    //читаем число из поля. При ошибке ShowError подсвечивает поле
    private bool ReadValue(TextBox box, string message, out double value)
    {
        if (Numbers.TryRead(box.Text, out value)) return true;
        ShowError(box, message);
        return false;
    }

    private void ShowError(TextBox box, string message)
    {
        box.Classes.Add("invalid");
        InputError.Text = message;
        InputError.IsVisible = true;
        box.Focus();
    }

    private void Run()
    {
        ClearResults();
        string formula = FormulaInput.Text ?? "";
        try
        {
            //превращаем введённый текст в функцию
            var f = Formula.Parse(formula);
            //a, b и ε. Для поиска нужны a < b, конечная длина интервала и ε > 0.
            if (!ReadValue(LeftInput, "Введите число для начала интервала.", out double a) ||
                !ReadValue(RightInput, "Введите число для конца интервала.", out double b) ||
                !ReadValue(PrecisionInput, "Введите число для точности.", out double eps)) return;
            if (a >= b || !double.IsFinite(b - a))
            {
                ShowError(RightInput, "Нужен конечный интервал, где a меньше b.");
                return;
            }
            if (eps <= 0)
            {
                ShowError(PrecisionInput, "Точность ε должна быть больше нуля.");
                return;
            }
            //алгоритм поиска выбирает свои точки отдельно.
            var values = new double[801];
            for (int i = 0; i < values.Length; i++)
            {
                double x = i == values.Length - 1 ? b : a + (b - a) * ((double)i / (values.Length - 1));
                values[i] = Search.Evaluate(f, x);
            }
            var method = GoldenMethod.IsChecked == true ? SearchMethod.Golden : SearchMethod.Dichotomy;
            var result = Search.Find(f, a, b, eps, method);
            Chart.Show(a, b, values, result);
            PlotFormula.Text = "f(x) = " + formula;
            int digits = Math.Max(0, (int)Math.Ceiling(-Math.Log10(eps))) + 1;
            double absX = Math.Abs(result.X);
            ResultX.Text = digits <= 9 && absX < 1e8 ? result.X.ToString($"F{digits}") : result.X.ToString("G17");
            ResultY.Text = result.Y.ToString("G11");
            Steps.Text = result.Iterations.ToString(CultureInfo.CurrentCulture);
            ToolTip.SetTip(ResultX, result.X.ToString("G17"));
            ToolTip.SetTip(ResultY, result.Y.ToString("G17"));
        }
        catch (FormulaException ex)
        {
            FormulaError.Text = ex.Message;
            FormulaError.IsVisible = true;
            FormulaInput.Classes.Add("invalid");
            FormulaInput.Focus();
            FormulaInput.SelectionStart = ex.Position;
            FormulaInput.SelectionEnd = Math.Min(ex.Position + 1, formula.Length);
        }
        catch (ArithmeticException ex)
        {
            InputError.Text = ex.Message;
            InputError.IsVisible = true;
        }
    }
}
