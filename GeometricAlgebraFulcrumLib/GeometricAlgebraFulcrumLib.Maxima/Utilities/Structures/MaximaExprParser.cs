#nullable enable

using System.Globalization;
using System.Numerics;
using System.Text;

namespace GeometricAlgebraFulcrumLib.Maxima.Utilities.Structures;

/// <summary>
/// The exception thrown when Maxima text can't be parsed into a <see cref="MaximaExpr"/>.
/// </summary>
public sealed class MaximaParseException(string message) : FormatException(message);

/// <summary>
/// A Pratt parser for Maxima's linear expression syntax. It reads the output of
/// <c>string(expr)</c> with <c>display2d:false</c>, and the hand-written expressions used in
/// samples. Binding powers follow Maxima's own parser.
/// </summary>
internal sealed class MaximaExprParser
{
    private enum TokenKind
    {
        Number,
        Name,
        String,
        Operator,
        End
    }

    private readonly record struct Token(TokenKind Kind, string Text, int Position);


    public static MaximaExpr Parse(string text)
    {
        var parser = new MaximaExprParser(text);
        var expr = parser.ParseExpression(0);

        // Allow a trailing statement terminator
        if (parser.Peek.Kind == TokenKind.Operator && parser.Peek.Text is ";" or "$")
            parser.Next();

        if (parser.Peek.Kind != TokenKind.End)
            throw parser.Error($"unexpected '{parser.Peek.Text}'");

        return expr;
    }


    private readonly string _text;
    private readonly List<Token> _tokens;
    private int _index;


    private MaximaExprParser(string text)
    {
        _text = text;
        _tokens = Tokenize(text);
    }


    private Token Peek
        => _tokens[_index];

    private Token Next()
    {
        return _tokens[_index++];
    }

    private MaximaParseException Error(string message)
    {
        return new MaximaParseException($"Can't parse Maxima expression at position {Peek.Position} ({message}): {_text}");
    }

    private void Expect(string op)
    {
        var token = Next();

        if (token.Kind != TokenKind.Operator || token.Text != op)
        {
            _index--;
            throw Error($"expected '{op}'");
        }
    }

    private bool IsOperator(string op)
    {
        return Peek.Kind == TokenKind.Operator && Peek.Text == op;
    }

    private static int LeftBindingPower(Token token)
    {
        if (token.Kind == TokenKind.Name)
            return token.Text switch
            {
                "and" => MaximaExprPrinter.PrecAnd,
                "or" => MaximaExprPrinter.PrecOr,
                _ => 0
            };

        if (token.Kind != TokenKind.Operator)
            return 0;

        return token.Text switch
        {
            "+" or "-" => MaximaExprPrinter.PrecSum,
            "*" or "/" => MaximaExprPrinter.PrecProduct,
            "." => MaximaExprPrinter.PrecDot,
            "^" or "**" => MaximaExprPrinter.PrecPower,
            "!" => MaximaExprPrinter.PrecPostfix,
            "=" or "#" or "<" or "<=" or ">" or ">=" => MaximaExprPrinter.PrecRelation,
            _ => 0
        };
    }

    private MaximaExpr ParseExpression(int rightBindingPower)
    {
        var left = ParsePrefix();

        while (LeftBindingPower(Peek) > rightBindingPower)
            left = ParseInfix(left, Next());

        return left;
    }

    private MaximaExpr ParsePrefix()
    {
        var token = Next();

        switch (token.Kind)
        {
            case TokenKind.Number:
                return ParseNumber(token.Text);

            case TokenKind.String:
                return ParsePostfixAccess(MaximaExpr.String(token.Text));

            case TokenKind.Name:
                if (token.Text == "not")
                    return MaximaExpr.Call("not", ParseExpression(MaximaExprPrinter.PrecNot));

                return ParseNameTail(token.Text);

            case TokenKind.Operator:
                switch (token.Text)
                {
                    case "-":
                    {
                        var operand = ParseExpression(MaximaExprPrinter.PrecNegation);

                        if (operand.IsInteger)
                            return MaximaExpr.Integer(-operand.IntegerValue);

                        if (operand.IsFloat)
                            return MaximaExpr.Float(-operand.FloatValue);

                        return MaximaExpr.Call("-", operand);
                    }

                    case "+":
                        return ParseExpression(MaximaExprPrinter.PrecNegation);

                    case "'":
                    {
                        // A quoted (noun) form such as 'diff(f(t),t,1)
                        var name = Next();
                        if (name.Kind == TokenKind.Name)
                            return ParseNameTail("'" + name.Text);

                        _index--;
                        return ParsePrefix();
                    }

                    case "(":
                    {
                        var inner = ParseExpression(0);
                        Expect(")");
                        return ParsePostfixAccess(inner);
                    }

                    case "[":
                    {
                        var items = ParseArguments("]");
                        return ParsePostfixAccess(MaximaExpr.Call(MaximaExpr.ListHead, items));
                    }
                }

                break;
        }

        _index--;
        throw Error(token.Kind == TokenKind.End ? "unexpected end of text" : $"unexpected '{token.Text}'");
    }

    private MaximaExpr ParseNameTail(string name)
    {
        // Operator names in function form, such as "+"(a,b)
        if (IsOperator("("))
        {
            Next();
            var args = ParseArguments(")");
            return ParsePostfixAccess(MaximaExpr.Call(name, args));
        }

        return ParsePostfixAccess(MaximaExpr.Symbol(name));
    }

    private MaximaExpr ParsePostfixAccess(MaximaExpr expr)
    {
        while (IsOperator("["))
        {
            Next();
            var indices = ParseArguments("]");
            expr = MaximaExpr.Call(MaximaExpr.SubscriptHead, [expr, .. indices]);
        }

        return expr;
    }

    private List<MaximaExpr> ParseArguments(string closing)
    {
        var args = new List<MaximaExpr>();

        if (IsOperator(closing))
        {
            Next();
            return args;
        }

        while (true)
        {
            args.Add(ParseExpression(0));

            if (IsOperator(","))
            {
                Next();
                continue;
            }

            Expect(closing);
            return args;
        }
    }

    private MaximaExpr ParseInfix(MaximaExpr left, Token token)
    {
        var op = token.Text;

        switch (op)
        {
            case "+":
                return Flatten("+", left, ParseExpression(MaximaExprPrinter.PrecSum));

            case "-":
            {
                var right = ParseExpression(MaximaExprPrinter.PrecSum);
                return Flatten("+", left, Negate(right));
            }

            case "*":
                return Flatten("*", left, ParseExpression(MaximaExprPrinter.PrecProduct));

            case "/":
                return MaximaExpr.Call("/", left, ParseExpression(MaximaExprPrinter.PrecProduct));

            case ".":
                return MaximaExpr.Call(".", left, ParseExpression(MaximaExprPrinter.PrecDot));

            case "^":
            case "**":
                // Right associative
                return MaximaExpr.Call("^", left, ParseExpression(MaximaExprPrinter.PrecPower - 1));

            case "!":
                return MaximaExpr.Call("!", left);

            case "and":
                return Flatten("and", left, ParseExpression(MaximaExprPrinter.PrecAnd));

            case "or":
                return Flatten("or", left, ParseExpression(MaximaExprPrinter.PrecOr));

            default:
                return MaximaExpr.Call(op, left, ParseExpression(MaximaExprPrinter.PrecRelation));
        }
    }

    private static MaximaExpr Negate(MaximaExpr expr)
    {
        if (expr.IsInteger) return MaximaExpr.Integer(-expr.IntegerValue);
        if (expr.IsFloat) return MaximaExpr.Float(-expr.FloatValue);

        return MaximaExpr.Call("-", expr);
    }

    private static MaximaExpr Flatten(string head, MaximaExpr left, MaximaExpr right)
    {
        var args = new List<MaximaExpr>();

        if (left.IsCallTo(head) && left.ArgsCount >= 2) args.AddRange(left.Args);
        else args.Add(left);

        args.Add(right);

        return MaximaExpr.Call(head, args);
    }

    private MaximaExpr ParseNumber(string text)
    {
        var isFloat = text.IndexOfAny(['.', 'e', 'E', 'b', 'B', 'd', 'D', 'f', 'F']) >= 0;

        if (!isFloat)
            return MaximaExpr.Integer(BigInteger.Parse(text, CultureInfo.InvariantCulture));

        // Maxima writes bigfloats as 1.5b-3; read every exponent marker as 'E'
        var normalized = text
            .Replace('b', 'E').Replace('B', 'E')
            .Replace('d', 'E').Replace('D', 'E')
            .Replace('f', 'E').Replace('F', 'E');

        if (!double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            throw Error($"bad number '{text}'");

        return MaximaExpr.Float(value);
    }


    private static readonly string[] Operators =
    [
        "**", "<=", ">=", ":=",
        "+", "-", "*", "/", "^", "=", "#", "<", ">", "(", ")", "[", "]", ",", "!", "'", ".", ";", "$", ":"
    ];

    private static List<Token> Tokenize(string text)
    {
        var tokens = new List<Token>();
        var i = 0;

        while (i < text.Length)
        {
            var c = text[i];

            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            var start = i;

            // Numbers: 12, 1.5, .5, 1.5E-20, 2.0b0
            if (char.IsDigit(c) || (c == '.' && i + 1 < text.Length && char.IsDigit(text[i + 1])))
            {
                while (i < text.Length && char.IsDigit(text[i])) i++;

                if (i < text.Length && text[i] == '.' && !(i + 1 < text.Length && text[i + 1] == '.'))
                {
                    // A '.' followed by a letter other than an exponent marker is the dot operator
                    var afterDot = i + 1 < text.Length ? text[i + 1] : '\0';
                    if (char.IsDigit(afterDot) || !IsNameStart(afterDot) || IsExponentMarker(afterDot, text, i + 1))
                    {
                        i++;
                        while (i < text.Length && char.IsDigit(text[i])) i++;
                    }
                }

                if (i < text.Length && IsExponentMarker(text[i], text, i))
                {
                    i++;
                    if (i < text.Length && text[i] is '+' or '-') i++;
                    while (i < text.Length && char.IsDigit(text[i])) i++;
                }

                tokens.Add(new Token(TokenKind.Number, text[start..i], start));
                continue;
            }

            if (IsNameStart(c))
            {
                var sb = new StringBuilder();

                while (i < text.Length && (IsNamePart(text[i]) || text[i] == '\\'))
                {
                    if (text[i] == '\\' && i + 1 < text.Length)
                    {
                        sb.Append(text[i + 1]);
                        i += 2;
                        continue;
                    }

                    sb.Append(text[i]);
                    i++;
                }

                tokens.Add(new Token(TokenKind.Name, sb.ToString(), start));
                continue;
            }

            if (c == '"')
            {
                var sb = new StringBuilder();
                i++;

                while (i < text.Length && text[i] != '"')
                {
                    if (text[i] == '\\' && i + 1 < text.Length) i++;
                    sb.Append(text[i]);
                    i++;
                }

                if (i >= text.Length)
                    throw new MaximaParseException($"Unterminated string in Maxima expression: {text}");

                i++;

                // A quoted operator name used as a function, such as "+"(a,b)
                var str = sb.ToString();
                if (i < text.Length && text[i] == '(' && str.Length > 0)
                    tokens.Add(new Token(TokenKind.Name, str, start));
                else
                    tokens.Add(new Token(TokenKind.String, str, start));

                continue;
            }

            var op = Operators.FirstOrDefault(o => string.CompareOrdinal(text, i, o, 0, o.Length) == 0);
            if (op is null)
                throw new MaximaParseException($"Unexpected character '{c}' at position {i} in Maxima expression: {text}");

            tokens.Add(new Token(TokenKind.Operator, op, start));
            i += op.Length;
        }

        tokens.Add(new Token(TokenKind.End, "", text.Length));

        return tokens;
    }

    private static bool IsExponentMarker(char c, string text, int pos)
    {
        if (c is not ('e' or 'E' or 'b' or 'B' or 'd' or 'D')) return false;

        var next = pos + 1 < text.Length ? text[pos + 1] : '\0';
        if (char.IsDigit(next)) return true;

        return next is '+' or '-' && pos + 2 < text.Length && char.IsDigit(text[pos + 2]);
    }

    private static bool IsNameStart(char c)
    {
        return char.IsLetter(c) || c is '%' or '_' or '?' or '&';
    }

    private static bool IsNamePart(char c)
    {
        return char.IsLetterOrDigit(c) || c is '%' or '_' or '?' or '&';
    }
}
