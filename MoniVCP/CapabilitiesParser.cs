using System.Globalization;

namespace MoniVCP
{
    internal sealed record ParsedCapabilities(
        string? DdcModel,
        IReadOnlyList<uint> SupportedInputs,
        IReadOnlyList<DDC.PowerMode> SupportedPowerModes,
        string? MccsVersion);

    internal static class CapabilitiesParser
    {
        private static readonly char[] ValueSeparators = { ' ', '\t', '\r', '\n', ',' };

        public static ParsedCapabilities Parse(string rawCapabilities)
        {
            if (string.IsNullOrWhiteSpace(rawCapabilities))
            {
                return new ParsedCapabilities(null, Array.Empty<uint>(), Array.Empty<DDC.PowerMode>(), null);
            }

            string? model = ExtractParenthesizedToken(rawCapabilities, "model")?.Trim();
            if (string.IsNullOrWhiteSpace(model))
                model = null;

            string? mccsVersion = ExtractParenthesizedToken(rawCapabilities, "mccs_ver")?.Trim();
            if (string.IsNullOrWhiteSpace(mccsVersion))
                mccsVersion = null;

            string? vcpBlock = ExtractParenthesizedToken(rawCapabilities, "vcp");
            var inputs = ParseInputSources(vcpBlock);
            var powerModes = ParsePowerModes(vcpBlock);

            return new ParsedCapabilities(model, inputs, powerModes, mccsVersion);
        }

        private static IReadOnlyList<uint> ParseInputSources(string? vcpBlock)
        {
            var inputs = new List<uint>();
            if (string.IsNullOrWhiteSpace(vcpBlock))
                return inputs;

            string? inputValues = ExtractVcpValues(vcpBlock, "60");
            if (string.IsNullOrWhiteSpace(inputValues))
                return inputs;

            var seen = new HashSet<uint>();
            foreach (var token in inputValues.Split(ValueSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (uint.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out uint code) &&
                    code > 0 &&
                    seen.Add(code))
                {
                    inputs.Add(code);
                }
            }

            return inputs;
        }

        private static IReadOnlyList<DDC.PowerMode> ParsePowerModes(string? vcpBlock)
        {
            var modes = new List<DDC.PowerMode>();
            if (string.IsNullOrWhiteSpace(vcpBlock))
                return modes;

            string? powerValues = ExtractVcpValues(vcpBlock, "D6");
            if (string.IsNullOrWhiteSpace(powerValues))
                return modes;

            var seen = new HashSet<DDC.PowerMode>();
            foreach (var token in powerValues.Split(ValueSeparators, StringSplitOptions.RemoveEmptyEntries))
            {
                if (byte.TryParse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte code) &&
                    Enum.IsDefined(typeof(DDC.PowerMode), code))
                {
                    var mode = (DDC.PowerMode)code;
                    if (seen.Add(mode))
                        modes.Add(mode);
                }
            }

            return modes;
        }

        private static string? ExtractParenthesizedToken(string text, string tokenName)
        {
            int searchStart = 0;
            while (searchStart < text.Length)
            {
                int idx = text.IndexOf(tokenName, searchStart, StringComparison.OrdinalIgnoreCase);
                if (idx < 0)
                    return null;

                bool validStart = idx == 0 || !char.IsLetterOrDigit(text[idx - 1]);
                int openParen = idx + tokenName.Length;
                while (openParen < text.Length && char.IsWhiteSpace(text[openParen]))
                    openParen++;

                if (validStart && openParen < text.Length && text[openParen] == '(')
                {
                    return ExtractBalancedContent(text, openParen);
                }

                searchStart = idx + tokenName.Length;
            }

            return null;
        }

        private static string? ExtractVcpValues(string vcpBlock, string vcpCodeHex)
        {
            int i = 0;
            int depth = 0;
            while (i < vcpBlock.Length)
            {
                char c = vcpBlock[i];
                if (c == '(')
                {
                    depth++;
                    i++;
                    continue;
                }
                if (c == ')')
                {
                    depth = Math.Max(0, depth - 1);
                    i++;
                    continue;
                }

                // Match top-level VCP code token inside vcp(...)
                if (depth == 0 && !char.IsWhiteSpace(c))
                {
                    int start = i;
                    while (i < vcpBlock.Length && !char.IsWhiteSpace(vcpBlock[i]) && vcpBlock[i] != '(' && vcpBlock[i] != ')')
                        i++;

                    string code = vcpBlock.Substring(start, i - start);
                    int next = i;
                    while (next < vcpBlock.Length && char.IsWhiteSpace(vcpBlock[next]))
                        next++;

                    if (code.Equals(vcpCodeHex, StringComparison.OrdinalIgnoreCase) &&
                        next < vcpBlock.Length &&
                        vcpBlock[next] == '(')
                    {
                        return ExtractBalancedContent(vcpBlock, next);
                    }
                    continue;
                }

                i++;
            }

            return null;
        }

        private static string? ExtractBalancedContent(string text, int openParenIndex)
        {
            int depth = 0;
            for (int i = openParenIndex; i < text.Length; i++)
            {
                if (text[i] == '(')
                    depth++;
                else if (text[i] == ')')
                {
                    depth--;
                    if (depth == 0)
                        return text.Substring(openParenIndex + 1, i - openParenIndex - 1);
                }
            }

            return null;
        }
    }
}
