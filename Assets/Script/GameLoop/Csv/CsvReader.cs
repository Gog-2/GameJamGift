using System.Collections.Generic;
using System.Text;

namespace Script.GameLoop.Csv
{
    public static class CsvReader
    {
        public static List<string[]> Parse(string csvText)
        {
            var rows = new List<string[]>();
            if (string.IsNullOrEmpty(csvText))
            {
                return rows;
            }

            int index = csvText[0] == '\uFEFF' ? 1 : 0;
            int length = csvText.Length;
            var currentRow = new List<string>();
            var fieldBuilder = new StringBuilder();
            bool inQuotes = false;
            bool fieldStarted = false;

            while (index < length)
            {
                char ch = csvText[index];

                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (index + 1 < length && csvText[index + 1] == '"')
                        {
                            fieldBuilder.Append('"');
                            index += 2;
                            continue;
                        }

                        inQuotes = false;
                        index++;
                        continue;
                    }

                    fieldBuilder.Append(ch);
                    index++;
                    continue;
                }

                if (ch == '"' && !fieldStarted && fieldBuilder.Length == 0)
                {
                    inQuotes = true;
                    fieldStarted = true;
                    index++;
                    continue;
                }

                if (ch == ',')
                {
                    currentRow.Add(fieldBuilder.ToString());
                    fieldBuilder.Clear();
                    fieldStarted = false;
                    index++;
                    continue;
                }

                if (ch == '\r' || ch == '\n')
                {
                    currentRow.Add(fieldBuilder.ToString());
                    fieldBuilder.Clear();
                    fieldStarted = false;

                    AddRowIfNotEmpty(rows, currentRow);
                    currentRow.Clear();

                    if (ch == '\r' && index + 1 < length && csvText[index + 1] == '\n')
                    {
                        index += 2;
                    }
                    else
                    {
                        index++;
                    }

                    continue;
                }

                fieldBuilder.Append(ch);
                fieldStarted = true;
                index++;
            }

            if (fieldStarted || fieldBuilder.Length > 0 || currentRow.Count > 0)
            {
                currentRow.Add(fieldBuilder.ToString());
                AddRowIfNotEmpty(rows, currentRow);
            }

            return rows;
        }

        private static void AddRowIfNotEmpty(List<string[]> rows, List<string> currentRow)
        {
            if (currentRow.Count == 1 && string.IsNullOrWhiteSpace(currentRow[0]))
            {
                return;
            }

            rows.Add(currentRow.ToArray());
        }
    }
}
