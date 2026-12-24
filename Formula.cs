using System.Globalization;
using MathEvaluation;
using MathEvaluation.Context;

namespace Minimum;

public static class Formula
{
    private sealed record Arguments(double x);

    public static Func<double,double> Parse(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) throw new FormulaException("Введите функцию", 0);
        if (text.Length > 512) throw new FormulaException("Максимум 512 символов", 512);
        try
        {
            //приводим запятую и знак минуса к единому виду и передаём формулу библиотеке MathEvaluator.
            using var expression = new MathExpression(text.Replace(',', '.').Replace('−', '-'), new ScientificMathContext(), CultureInfo.InvariantCulture);
            var evaluate = expression.Compile(new Arguments(0d));
            return x => evaluate(new Arguments(x));
        }
        catch (MathExpressionException ex)
        {
            throw new FormulaException("Проверьте запись функции", Math.Clamp(ex.InvalidTokenPosition,0,text.Length));
        }
    }
}
public sealed class FormulaException(string message, int position)
    : FormatException($"{message} (позиция {position + 1}).")
{
    public int Position { get; } = position;
}

internal static class Numbers
{
    internal static bool TryRead(string? text, out double value) =>
        double.TryParse(text?.Replace(',', '.').Replace('−', '-'), NumberStyles.Float,
            CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
}


