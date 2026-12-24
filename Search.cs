namespace Minimum;

public enum SearchMethod { Golden, Dichotomy }
public record MinimumResult(double X, double Y, int Iterations, double Left, double Right);

public static class Search
{
    public static double Evaluate(Func<double, double> f, double x)
    {
        var y = f(x);
        if (!double.IsFinite(y))
            throw new ArithmeticException($"При x = {x:G8} значение функции не определено или слишком велико. Измените формулу или границы.");
        return y;
    }

    public static MinimumResult Find(Func<double, double> f, double a, double b, double eps, SearchMethod method)
    {
        if (!double.IsFinite(b - a) || a >= b || !double.IsFinite(eps) || eps <= 0)
            throw new ArgumentException("Нужны конечный интервал a < b и точность ε > 0.");
        double initialA = a, initialB = b;
        double fa = Evaluate(f, a), fb = Evaluate(f, b);
        // Золотое сечение: выбираем две точки на 38,2 % и 61,8 % длины интервала.
        const double ratio = 0.6180339887498948482;
        double x1 = b - ratio * (b - a), x2 = a + ratio * (b - a);
        double y1 = 0, y2 = 0;
        int steps = 0;
        while (b - a > eps)
        {
            // Дихотомия: на каждом шаге берём две близкие точки по разные стороны от середины интервала.
            if (method == SearchMethod.Dichotomy)
            {
                double mid = a + (b - a) / 2;
                double width = b - a;
                double offset = Math.Min(width / 8, Math.Max(width / 100, eps / 4));
                x1 = Math.Min(mid - offset, Math.BitDecrement(mid));
                x2 = Math.Max(mid + offset, Math.BitIncrement(mid));
            }
            // Дихотомия вычисляет оба значения на каждом шаге, золотое сечение — только на первом
            if (!(a < x1 && x1 < x2 && x2 < b))
                throw new ArithmeticException("Для этих границ достигнут предел точности чисел. Увеличьте ε.");
            if (method == SearchMethod.Dichotomy || steps == 0)
            {
                y1 = Evaluate(f, x1);
                y2 = Evaluate(f, x2);
            }
            // Золотое сечение: сохраняем одну прежнюю точку и её значение, вычисляем только одну новую точку.
            if (y1 <= y2)
            {
                b = x2;
                if (method == SearchMethod.Golden)
                {
                    x2 = x1; y2 = y1;
                    x1 = b - ratio * (b - a);
                    if (b - a > eps) y1 = Evaluate(f, x1);
                }
            }
            else
            {
                a = x1;
                if (method == SearchMethod.Golden)
                {
                    x1 = x2; y1 = y2;
                    x2 = a + ratio * (b - a);
                    if (b - a > eps) y2 = Evaluate(f, x2);
                }
            }
            steps++;
        }
        double x = a + (b - a) / 2, y = Evaluate(f, x);
        if (a == initialA && fa < y) { x = a; y = fa; }
        if (b == initialB && fb < y) { x = b; y = fb; }
        return new(x, y, steps, a, b);
    }
}
