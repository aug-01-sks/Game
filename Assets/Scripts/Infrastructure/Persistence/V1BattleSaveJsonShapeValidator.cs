using System.Collections.Generic;

namespace Rpg.Infrastructure.Persistence
{
    /// <summary>
    /// JsonUtility 会把缺失数值字段默认为零；这里在反序列化前验证 v1 必需字段的存在和类型。
    /// </summary>
    public static class V1BattleSaveJsonShapeValidator
    {
        public static bool IsComplete(string json)
        {
            if (!JsonShapeParser.TryParse(json, out JsonNode root) || root.Kind != JsonNodeKind.Object)
            {
                return false;
            }

            return Has(root, "version", JsonNodeKind.Number) &&
                   Has(root, "sceneName", JsonNodeKind.String) &&
                   HasActor(root, "player") &&
                   HasActor(root, "enemy");
        }

        private static bool HasActor(JsonNode root, string name)
        {
            if (!TryGet(root, name, JsonNodeKind.Object, out JsonNode actor) ||
                !TryGet(actor, "position", JsonNodeKind.Object, out JsonNode position) ||
                !TryGet(actor, "rotation", JsonNodeKind.Object, out JsonNode rotation))
            {
                return false;
            }

            return Has(actor, "health", JsonNodeKind.Number) &&
                   Has(position, "x", JsonNodeKind.Number) &&
                   Has(position, "y", JsonNodeKind.Number) &&
                   Has(position, "z", JsonNodeKind.Number) &&
                   Has(rotation, "x", JsonNodeKind.Number) &&
                   Has(rotation, "y", JsonNodeKind.Number) &&
                   Has(rotation, "z", JsonNodeKind.Number) &&
                   Has(rotation, "w", JsonNodeKind.Number);
        }

        private static bool Has(JsonNode node, string name, JsonNodeKind kind)
        {
            return TryGet(node, name, kind, out _);
        }

        private static bool TryGet(JsonNode node, string name, JsonNodeKind kind, out JsonNode value)
        {
            value = null;
            return node.Fields != null &&
                   node.Fields.TryGetValue(name, out value) &&
                   value.Kind == kind;
        }

        private enum JsonNodeKind
        {
            Object,
            String,
            Number,
            Literal
        }

        private sealed class JsonNode
        {
            public JsonNodeKind Kind;
            public Dictionary<string, JsonNode> Fields;
        }

        private sealed class JsonShapeParser
        {
            private readonly string text;
            private int index;

            private JsonShapeParser(string text)
            {
                this.text = text;
            }

            public static bool TryParse(string text, out JsonNode root)
            {
                root = null;
                if (string.IsNullOrWhiteSpace(text))
                {
                    return false;
                }

                JsonShapeParser parser = new JsonShapeParser(text);
                return parser.TryReadValue(out root) && parser.SkipWhiteSpaceAndIsAtEnd();
            }

            private bool TryReadValue(out JsonNode node)
            {
                node = null;
                SkipWhiteSpace();
                if (index >= text.Length)
                {
                    return false;
                }

                if (text[index] == '{')
                {
                    return TryReadObject(out node);
                }

                if (text[index] == '"')
                {
                    if (!TryReadString(out _))
                    {
                        return false;
                    }

                    node = new JsonNode { Kind = JsonNodeKind.String };
                    return true;
                }

                if (text[index] == '-' || IsDigit(text[index]))
                {
                    if (!TryReadNumber())
                    {
                        return false;
                    }

                    node = new JsonNode { Kind = JsonNodeKind.Number };
                    return true;
                }

                if (TryReadLiteral("true") || TryReadLiteral("false") || TryReadLiteral("null"))
                {
                    node = new JsonNode { Kind = JsonNodeKind.Literal };
                    return true;
                }

                return false;
            }

            private bool TryReadObject(out JsonNode node)
            {
                node = new JsonNode
                {
                    Kind = JsonNodeKind.Object,
                    Fields = new Dictionary<string, JsonNode>()
                };
                index++;
                SkipWhiteSpace();
                if (TryConsume('}'))
                {
                    return true;
                }

                while (index < text.Length)
                {
                    if (!TryReadString(out string name) || node.Fields.ContainsKey(name))
                    {
                        return false;
                    }

                    SkipWhiteSpace();
                    if (!TryConsume(':') || !TryReadValue(out JsonNode value))
                    {
                        return false;
                    }

                    node.Fields.Add(name, value);
                    SkipWhiteSpace();
                    if (TryConsume('}'))
                    {
                        return true;
                    }

                    if (!TryConsume(','))
                    {
                        return false;
                    }

                    SkipWhiteSpace();
                }

                return false;
            }

            private bool TryReadString(out string value)
            {
                value = null;
                SkipWhiteSpace();
                if (!TryConsume('"'))
                {
                    return false;
                }

                int start = index;
                System.Text.StringBuilder builder = null;
                while (index < text.Length)
                {
                    char current = text[index++];
                    if (current == '"')
                    {
                        if (builder == null)
                        {
                            value = text.Substring(start, index - start - 1);
                        }
                        else
                        {
                            value = builder.ToString();
                        }

                        return true;
                    }

                    if (current < 0x20)
                    {
                        return false;
                    }

                    if (current != '\\')
                    {
                        builder?.Append(current);
                        continue;
                    }

                    if (builder == null)
                    {
                        builder = new System.Text.StringBuilder();
                        builder.Append(text, start, index - start - 1);
                    }

                    if (index >= text.Length)
                    {
                        return false;
                    }

                    char escaped = text[index++];
                    if (escaped == 'u')
                    {
                        if (index + 4 > text.Length)
                        {
                            return false;
                        }

                        for (int i = 0; i < 4; i++)
                        {
                            if (!IsHex(text[index + i]))
                            {
                                return false;
                            }
                        }

                        index += 4;
                        builder.Append('?');
                    }
                    else if ("\"\\/bfnrt".IndexOf(escaped) >= 0)
                    {
                        builder.Append(escaped);
                    }
                    else
                    {
                        return false;
                    }
                }

                return false;
            }

            private bool TryReadNumber()
            {
                if (TryConsume('-') && index >= text.Length)
                {
                    return false;
                }

                if (TryConsume('0'))
                {
                    if (index < text.Length && IsDigit(text[index]))
                    {
                        return false;
                    }
                }
                else if (!ReadDigits())
                {
                    return false;
                }

                if (TryConsume('.') && !ReadDigits())
                {
                    return false;
                }

                if (index < text.Length && (text[index] == 'e' || text[index] == 'E'))
                {
                    index++;
                    if (index < text.Length && (text[index] == '+' || text[index] == '-'))
                    {
                        index++;
                    }

                    if (!ReadDigits())
                    {
                        return false;
                    }
                }

                return true;
            }

            private bool ReadDigits()
            {
                int start = index;
                while (index < text.Length && IsDigit(text[index]))
                {
                    index++;
                }

                return index > start;
            }

            private bool TryReadLiteral(string literal)
            {
                if (index + literal.Length > text.Length ||
                    string.CompareOrdinal(text, index, literal, 0, literal.Length) != 0)
                {
                    return false;
                }

                index += literal.Length;
                return true;
            }

            private bool SkipWhiteSpaceAndIsAtEnd()
            {
                SkipWhiteSpace();
                return index == text.Length;
            }

            private void SkipWhiteSpace()
            {
                while (index < text.Length && char.IsWhiteSpace(text[index]))
                {
                    index++;
                }
            }

            private bool TryConsume(char expected)
            {
                if (index >= text.Length || text[index] != expected)
                {
                    return false;
                }

                index++;
                return true;
            }

            private static bool IsDigit(char value) => value >= '0' && value <= '9';

            private static bool IsHex(char value)
            {
                return IsDigit(value) ||
                       (value >= 'a' && value <= 'f') ||
                       (value >= 'A' && value <= 'F');
            }
        }
    }
}
