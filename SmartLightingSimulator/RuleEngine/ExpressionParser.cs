using System.Linq.Expressions;
using System.Text.RegularExpressions;
using SmartLightingSimulator.Models;

namespace SmartLightingSimulator.RuleEngine;

public static class ExpressionParser
{
    private static readonly Dictionary<string, Func<Expression, Expression, Expression>> BinaryOperators = new()
    {
        { "&&", Expression.AndAlso },
        { "||", Expression.OrElse },
        { "==", Expression.Equal },
        { "!=", Expression.NotEqual },
        { ">", Expression.GreaterThan },
        { "<", Expression.LessThan },
        { ">=", Expression.GreaterThanOrEqual },
        { "<=", Expression.LessThanOrEqual },
        { "+", Expression.Add },
        { "-", Expression.Subtract },
        { "*", Expression.Multiply },
        { "/", Expression.Divide }
    };

    private static readonly Dictionary<string, string> VariableAliases = new()
    {
        { "光线", "LightIntensity" },
        { "光照", "LightIntensity" },
        { "light", "LightIntensity" },
        { "lux", "LightIntensity" },
        { "有人", "IsPersonPresent" },
        { "人体", "IsPersonPresent" },
        { "motion", "IsPersonPresent" },
        { "小时", "Hour" },
        { "时", "Hour" },
        { "hour", "Hour" },
        { "分钟", "Minute" },
        { "分", "Minute" },
        { "minute", "Minute" }
    };

    public static Func<RuleContext, bool> Parse(string expression)
    {
        var processed = PreprocessExpression(expression);
        var parameter = Expression.Parameter(typeof(RuleContext), "ctx");
        var body = ParseExpression(processed, parameter);
        var lambda = Expression.Lambda<Func<RuleContext, bool>>(body, parameter);
        return lambda.Compile();
    }

    private static string PreprocessExpression(string expression)
    {
        var result = expression.Replace("AND", "&&").Replace("OR", "||").Replace("NOT ", "!").Replace("NOT", "!");
        result = Regex.Replace(result, @"\btrue\b", "True", RegexOptions.IgnoreCase);
        result = Regex.Replace(result, @"\bfalse\b", "False", RegexOptions.IgnoreCase);
        return result;
    }

    private static Expression ParseExpression(string expression, ParameterExpression parameter)
    {
        expression = expression.Trim();
        if (expression.StartsWith('(') && expression.EndsWith(')') && IsMatchingParentheses(expression))
        {
            return ParseExpression(expression.Substring(1, expression.Length - 2), parameter);
        }

        if (expression.StartsWith('!'))
        {
            var inner = ParseExpression(expression.Substring(1), parameter);
            return Expression.Not(inner);
        }

        var (left, op, right) = SplitByLowestPrecedence(expression);
        if (op != null)
        {
            var leftExpr = ParseExpression(left, parameter);
            var rightExpr = ParseExpression(right, parameter);
            var opFunc = BinaryOperators[op];

            if (leftExpr.Type == typeof(bool) && rightExpr.Type == typeof(bool))
            {
                return opFunc(leftExpr, rightExpr);
            }

            if (leftExpr.Type == typeof(bool) || rightExpr.Type == typeof(bool))
            {
                if (leftExpr.Type != typeof(bool))
                {
                    leftExpr = Expression.NotEqual(leftExpr, Expression.Constant(0));
                }
                if (rightExpr.Type != typeof(bool))
                {
                    rightExpr = Expression.NotEqual(rightExpr, Expression.Constant(0));
                }
                return opFunc(leftExpr, rightExpr);
            }

            if (leftExpr.Type != rightExpr.Type)
            {
                if (leftExpr.Type == typeof(double) || rightExpr.Type == typeof(double))
                {
                    if (leftExpr.Type != typeof(double))
                        leftExpr = Expression.Convert(leftExpr, typeof(double));
                    if (rightExpr.Type != typeof(double))
                        rightExpr = Expression.Convert(rightExpr, typeof(double));
                }
            }

            return opFunc(leftExpr, rightExpr);
        }

        return ParseValue(expression, parameter);
    }

    private static bool IsMatchingParentheses(string expression)
    {
        int count = 0;
        for (int i = 0; i < expression.Length; i++)
        {
            if (expression[i] == '(') count++;
            else if (expression[i] == ')') count--;
            if (count == 0 && i < expression.Length - 1) return false;
        }
        return count == 0;
    }

    private static (string Left, string Op, string Right) SplitByLowestPrecedence(string expression)
    {
        var precedence = new Dictionary<string, int>
        {
            { "||", 0 },
            { "&&", 1 },
            { "==", 2 },
            { "!=", 2 },
            { ">", 3 },
            { "<", 3 },
            { ">=", 3 },
            { "<=", 3 },
            { "+", 4 },
            { "-", 4 },
            { "*", 5 },
            { "/", 5 }
        };

        int minPrec = int.MaxValue;
        int minIndex = -1;
        string minOp = string.Empty;
        int parenCount = 0;

        for (int i = 0; i < expression.Length; i++)
        {
            if (expression[i] == '(') parenCount++;
            else if (expression[i] == ')') parenCount--;

            if (parenCount == 0)
            {
                foreach (var op in precedence.Keys.OrderByDescending(o => o.Length))
                {
                    if (i + op.Length <= expression.Length && expression.Substring(i, op.Length) == op)
                    {
                        if (precedence[op] < minPrec)
                        {
                            minPrec = precedence[op];
                            minIndex = i;
                            minOp = op;
                        }
                        break;
                    }
                }
            }
        }

        if (minIndex == -1) return (expression, null!, null!);
        return (expression.Substring(0, minIndex), minOp, expression.Substring(minIndex + minOp.Length));
    }

    private static Expression ParseValue(string value, ParameterExpression parameter)
    {
        value = value.Trim();

        if (value.Equals("True", StringComparison.OrdinalIgnoreCase))
            return Expression.Constant(true);
        if (value.Equals("False", StringComparison.OrdinalIgnoreCase))
            return Expression.Constant(false);

        if (double.TryParse(value, out var num))
            return Expression.Constant(num);

        if (value.StartsWith('"') && value.EndsWith('"'))
            return Expression.Constant(value.Substring(1, value.Length - 2));

        if (value.StartsWith("传感器[") && value.EndsWith("]"))
        {
            var sensorName = value.Substring(4, value.Length - 5);
            var dictProperty = Expression.Property(parameter, nameof(RuleContext.SensorValues));
            var key = Expression.Constant(sensorName);
            var tryGetValue = typeof(Dictionary<string, double>).GetMethod("TryGetValue");
            var valueVariable = Expression.Variable(typeof(double), "sensorValue");
            var hasValue = Expression.Variable(typeof(bool), "hasValue");
            var block = Expression.Block(
                new[] { valueVariable, hasValue },
                Expression.Assign(hasValue, Expression.Call(dictProperty, tryGetValue!, key, valueVariable)),
                Expression.Condition(hasValue, valueVariable, Expression.Constant(0.0))
            );
            return block;
        }

        var propertyName = value;
        if (VariableAliases.TryGetValue(value, out var alias))
        {
            propertyName = alias;
        }

        var property = typeof(RuleContext).GetProperty(propertyName);
        if (property != null)
        {
            return Expression.Property(parameter, property);
        }

        var dictProp = Expression.Property(parameter, nameof(RuleContext.SensorValues));
        var keyExpr = Expression.Constant(value);
        var tryGetValueMethod = typeof(Dictionary<string, double>).GetMethod("TryGetValue");
        var valueVar = Expression.Variable(typeof(double), "sensorVal");
        var hasVal = Expression.Variable(typeof(bool), "hasVal");
        var sensorBlock = Expression.Block(
            new[] { valueVar, hasVal },
            Expression.Assign(hasVal, Expression.Call(dictProp, tryGetValueMethod!, keyExpr, valueVar)),
            Expression.Condition(hasVal, valueVar, Expression.Constant(0.0))
        );
        return sensorBlock;
    }
}
