using System;
using System.Globalization;
using System.IO;

namespace Compiler
{
    public abstract class BaseCompiler
    {
        // Compilers may add non-fatal errors here. ProcessManager will collect
        // these after compilation and include them in the global report.
        public List<ValidationError> CompilerErrors { get; } = new List<ValidationError>();

        // Tracks files that have already been created by any compiler during this
        // run. The first write to a given output path will truncate/create the
        // file; subsequent writes will append. This is static so multiple
        // compiler instances writing the same output file behave consistently.
        private static readonly object _writtenFilesLock = new object();
        private static readonly HashSet<string> _createdOutputFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public static string OutputPath { get; set; }
        public string SourceFileName { get; set; } = string.Empty;
        // Absolute path to the original source file. Populated by ProcessManager
        // for cases where compilers need to read or copy the original file.
        public string SourceAbsolutePath { get; set; } = string.Empty;

        /// Calculates the Hearts of Iron IV 'cost' value based on a duration and time unit.
        public static string GetHoi4Cost(double value, string unit)
        {
            // Clean up the unit string to avoid casing or spacing issues
            string timeUnit = unit.Trim().ToLower();

            double finalCost;

            if (timeUnit == "weeks" || timeUnit == "week")
            {
                // If it's in weeks, 1 cost = 1 week
                finalCost = value;
            }


            else
            {
                // Default to 'days' calculation (1 cost unit = 7 days)
                double exactCost = value / 7.0;

                // Add the small buffer for HOI4 UI display accuracy
                double safeCost = exactCost + 0.001;

                // Round to 3 decimal places
                finalCost = (Math.Round(safeCost, 3)); //-0.02; // -0.02 to ensure the value is slightly lower then the exact cost/rounded up wich could cause a issue that 1 day could show up ad 2 days ingame
            }

            // "G" format string keeps it compact (e.g., 1.43 instead of 1.430)
            // InvariantCulture guarantees the dot (.) separator
            return finalCost.ToString("G", CultureInfo.InvariantCulture);
        }

        // overload that exposes the 'created' flag so callers can write one-time
        // headers when a file is created for the first time during a run.
        protected void WriteFile(string relativeSubfolder, string fileName, string extension, Action<StreamWriter, bool> writeAction)
        {
            if (writeAction == null) return;

            if (string.IsNullOrWhiteSpace(extension)) extension = ".txt";
            if (!extension.StartsWith(".")) extension = "." + extension;

            // Determine the output file name. Prefer an explicit fileName supplied by the caller.
            // If none is supplied, fall back to the original source file name when available.
            // If neither is available, use a generic fallback to avoid throwing here.
            string finalName;
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                finalName = Path.GetFileNameWithoutExtension(fileName);
            }
            else if (!string.IsNullOrWhiteSpace(SourceFileName))
            {
                finalName = Path.GetFileNameWithoutExtension(SourceFileName);
            }
            else
            {
                finalName = "output";
            }

            // Enforce game engine localisation file naming convention for YAML outputs.
            // All .yml localisation files must end with the _l_english suffix before the extension.
            if (extension.Equals(".yml", StringComparison.OrdinalIgnoreCase))
            {
                const string locSuffix = "_l_english";
                if (!finalName.EndsWith(locSuffix, StringComparison.OrdinalIgnoreCase))
                {
                    finalName = finalName + locSuffix;
                }
            }

            var subfolder = string.IsNullOrWhiteSpace(relativeSubfolder) ? OutputPath : Path.Combine(OutputPath, relativeSubfolder);
            Directory.CreateDirectory(subfolder);
            var outPath = Path.Combine(subfolder, finalName + extension);

            bool shouldCreate = false;
            lock (_writtenFilesLock)
            {
                if (!_createdOutputFiles.Contains(outPath))
                {
                    shouldCreate = true;
                    _createdOutputFiles.Add(outPath);
                }
            }

            var fileMode = shouldCreate ? FileMode.Create : FileMode.Append;

            // Golden Rule Check: ONLY .yml files are allowed to have a BOM encoding!
            bool useBOM = extension.Equals(".yml", StringComparison.OrdinalIgnoreCase);
            var encoding = new System.Text.UTF8Encoding(useBOM);

            using (var fs = new FileStream(outPath, fileMode, FileAccess.Write, FileShare.Read))
            using (var sw = new StreamWriter(fs, encoding) { NewLine = "\n" })
            {
                writeAction(sw, shouldCreate);
            }

            // Handle cache update with the output file path, source filename, and source path
            CacheHandler.HandleCacheUpdate(outPath, SourceFileName, SourceAbsolutePath);
        }



        public static string Ident(int level)
        {
            if (level <= 0) return string.Empty;

            int spaceCount = level * 4;

            // Fast path for common indentation depths to bypass allocation completely
            return spaceCount switch
            {
                4 => "    ",
                8 => "        ",
                12 => "            ",
                16 => "                ",
                // Fallback that builds the exact string size perfectly in memory without concatenation loops
                _ => string.Create(spaceCount, spaceCount, (span, count) => span.Fill(' '))
            };
        }

        /// Generates a country-tag-dependent localization key.
        /// If countryTag is provided, returns: countryTag_baseKey
        /// Otherwise, returns just: baseKey
        protected static string GenerateCountryTagLocalizationKey(string baseKey, string? countryTag)
        {
            if (string.IsNullOrEmpty(countryTag))
            {
                return baseKey;
            }
            return $"{countryTag}_{baseKey}";
        }

        public abstract void Compile();

        /// Clears the internal tracker of output files that have been created during
        /// the current process run. Call at the start of a full processing pass so
        /// files are created/truncated on first write within that pass instead of
        /// being treated as already-created and appended to.
        public static void ResetCreatedOutputFiles()
        {
            lock (_writtenFilesLock)
            {
                _createdOutputFiles.Clear();
            }
        }

        /// Writes a collection of parsed lines (items that expose a depth and trimmedLine)
        /// to the StreamWriter while converting simple syntax keywords into bracketed
        /// blocks (and/or/not -> "and = {" etc, if/else if/else with limit/then handling).
        /// The method accepts optional selectors for depth and text; if not supplied
        /// it will attempt to read properties named "depth" and "trimmedLine" via reflection.
        protected void WriteAllowedWithConversions<T>(StreamWriter sw, IEnumerable<T> allowed, Func<T, int>? depthSelector = null, Func<T, string>? textSelector = null)
        {
            if (sw == null) throw new ArgumentNullException(nameof(sw));
            if (allowed == null) return;

            var list = new List<(int depth, string text)>();

            foreach (var item in allowed)
            {
                int depth = 0;
                string text = string.Empty;

                if (depthSelector != null) depth = depthSelector(item);
                if (textSelector != null) text = textSelector(item) ?? string.Empty;

                if (depthSelector == null || textSelector == null)
                {
                    var t = item?.GetType();
                    if (t != null)
                    {
                        if (depthSelector == null)
                        {
                            var pd = t.GetProperty("depth") ?? t.GetProperty("Depth");
                            if (pd != null)
                            {
                                try { depth = Convert.ToInt32(pd.GetValue(item)); } catch { depth = 0; }
                            }
                        }

                        if (textSelector == null)
                        {
                            var pt = t.GetProperty("trimmedLine") ?? t.GetProperty("TrimmedLine") ?? t.GetProperty("text") ?? t.GetProperty("Text");
                            if (pt != null)
                            {
                                try { text = Convert.ToString(pt.GetValue(item)) ?? string.Empty; } catch { text = string.Empty; }
                            }
                        }
                    }
                }

                if (string.IsNullOrEmpty(text) && item != null) text = item.ToString() ?? string.Empty;

                text = SanitizeForOutput(text).TrimEnd();
                list.Add((depth, text));
            }

            static string Normalize(string s) => System.Text.RegularExpressions.Regex.Replace(s.Trim(), "\\s+", " ").ToLowerInvariant();

            var openBlocks = new Stack<int>();

            int ProcessRange(int start, int end, int parentDepth)
            {
                int i = start;
                string startStack = string.Join(",", openBlocks.Reverse());
                try
                {
                    Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-RANGE",
                        $"[RANGE-START] ProcessRange: start={start}, end={end}, parentDepth={parentDepth}, stackCount={openBlocks.Count}, stack={startStack}");
                }
                catch { }

                while (i < end)
                {
                    var (depth, text) = list[i];
                    if (depth <= parentDepth) break;

                    var lower = Normalize(text);
                    string preview = text.Substring(0, Math.Min(35, text.Length));
                    string loopStack = string.Join(",", openBlocks.Reverse());

                    try
                    {
                        Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-LOOP",
                            $"[LOOP-{i}] depth={depth} vs parentDepth={parentDepth}, text='{preview}...', stack={loopStack}");
                    }
                    catch { }

                    // Close open blocks whose opening depth is at or below the current line's depth
                    while (openBlocks.Count > 0 && openBlocks.Peek() >= depth)
                    {
                        int blockDepth = openBlocks.Pop();
                        sw.WriteLine(Ident(blockDepth) + "}");
                        string afterCloseStack = openBlocks.Count > 0 ? string.Join(",", openBlocks.Reverse()) : "<empty>";

                        try
                        {
                            Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-AUTO-CLOSE",
                                $"[AUTO-CLOSE] i={i}: Popped depth {blockDepth} for current depth={depth}. Stack after: {afterCloseStack}");
                        }
                        catch { }
                    }

                    // If an explicit closing brace line arrives, handle it once without duplicating
                    if (text.Trim() == "}")
                    {
                        if (openBlocks.Count == 0)
                        {
                            try
                            {
                                Compiler.Logging.Logger.LogComponent("COMPILER-WARNING",
                                    $"[WARNING] i={i}: Explicit '}}' at depth {depth} with empty openBlocks stack.");
                            }
                            catch { }
                        }
                        else if (openBlocks.Peek() == depth)
                        {
                            int closedDepth = openBlocks.Pop();
                            try
                            {
                                Compiler.Logging.Logger.LogComponent("COMPILER-WARNING",
                                    $"[WARNING] i={i}: Explicit '}}' at depth {depth} matched and popped open block {closedDepth}.");
                            }
                            catch { }
                        }

                        sw.WriteLine(Ident(depth) + "}");
                        i++;
                        continue;
                    }

                    if (text.Contains("= {"))
                    {
                        int openBraces = text.Count(ch => ch == '{');
                        int closeBraces = text.Count(ch => ch == '}');
                        string openPreview = text.Substring(0, Math.Min(30, text.Length));

                        try
                        {
                            Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-OPEN",
                                $"[OPEN] i={i}: depth={depth}, '{openPreview}...', opens={openBraces}, closes={closeBraces}");
                        }
                        catch { }

                        sw.WriteLine(Ident(depth) + text);
                        if (openBraces > closeBraces)
                        {
                            openBlocks.Push(depth);
                            string pushedStack = string.Join(",", openBlocks.Reverse());

                            try
                            {
                                Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-PUSH",
                                    $"[PUSH] i={i}: Pushed depth {depth}. Stack: {pushedStack}");
                            }
                            catch { }
                        }
                        i++;
                        continue;
                    }

                    var opMatch = System.Text.RegularExpressions.Regex.Match(text, "^(\\s*)(and|or|not)\\b(.*)$", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
                    if (opMatch.Success)
                    {
                        string keyword = opMatch.Groups[2].Value.ToLowerInvariant();
                        string remainder = opMatch.Groups[3].Value ?? string.Empty;
                        remainder = remainder.TrimStart();

                        sw.WriteLine(Ident(depth) + keyword + " = {");

                        if (!string.IsNullOrEmpty(remainder))
                        {
                            sw.WriteLine(Ident(depth + 1) + remainder);
                        }

                        i = ProcessRange(i + 1, end, depth);
                        sw.WriteLine(Ident(depth) + "}");
                        continue;
                    }

                    if (lower == "if" || lower == "else if" || lower == "else")
                    {
                        string name = lower == "if" ? "if" : (lower == "else" ? "else" : "else_if");
                        sw.WriteLine(Ident(depth) + name + " = {");
                        openBlocks.Push(depth);

                        int j = i + 1;
                        var condLines = new List<(int depth, string text)>();
                        if (lower != "else")
                        {
                            while (j < end && list[j].depth > depth && Normalize(list[j].text) != "then")
                            {
                                condLines.Add(list[j]);
                                j++;
                            }
                        }

                        if (condLines.Count > 0)
                        {
                            int limitIndent = condLines.Min(x => x.depth);

                            for (int k = i + 1; k < j; k++)
                            {
                                var t = list[k];
                                list[k] = (t.depth + 1, t.text);
                            }

                            sw.WriteLine(Ident(limitIndent) + "limit = {");
                            ProcessRange(i + 1, j, limitIndent);
                            sw.WriteLine(Ident(limitIndent) + "}");

                            for (int k = i + 1; k < j; k++)
                            {
                                var t = list[k];
                                list[k] = (t.depth - 1, t.text);
                            }
                        }

                        if (j < end && list[j].depth > depth && Normalize(list[j].text) == "then") j++;

                        if (lower == "if" || lower == "else if")
                        {
                            int bodyStart = j;
                            int bodyEnd = j;
                            while (bodyEnd < end && list[bodyEnd].depth > depth) bodyEnd++;

                            for (int k = bodyStart; k < bodyEnd; k++)
                            {
                                var t = list[k];
                                list[k] = (t.depth - 1, t.text);
                            }

                            j = ProcessRange(bodyStart, bodyEnd, depth - 1);

                            for (int k = bodyStart; k < bodyEnd; k++)
                            {
                                var t = list[k];
                                list[k] = (t.depth + 1, t.text);
                            }
                        }
                        else
                        {
                            j = ProcessRange(j, end, depth);
                        }

                        i = j;
                        continue;
                    }

                    string outStack = string.Join(",", openBlocks.Reverse());
                    try
                    {
                        Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-OUTPUT",
                            $"[OUTPUT] i={i}: depth={depth}, text='{preview}...', stack={outStack}");
                    }
                    catch { }

                    sw.WriteLine(Ident(depth) + text);
                    i++;
                }

                string flushStack = string.Join(",", openBlocks.Reverse());
                int topOfStack = openBlocks.Count > 0 ? openBlocks.Peek() : -1;

                try
                {
                    Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-FLUSH",
                        $"[FLUSH-START] i={i}, stack: {flushStack}, topOfStack={topOfStack} > {parentDepth}?");
                }
                catch { }

                while (openBlocks.Count > 0 && openBlocks.Peek() > parentDepth)
                {
                    int blockDepth = openBlocks.Pop();
                    sw.WriteLine(Ident(blockDepth) + "}");
                    string remainingStack = openBlocks.Count > 0 ? string.Join(",", openBlocks.Reverse()) : "<empty>";

                    try
                    {
                        Compiler.Logging.Logger.LogComponent("COMPILER-WARNING",
                            $"[WARNING] Range [{start}..{end}) exited with unclosed block at depth {blockDepth} (parentDepth={parentDepth}). Auto-closing.");
                        Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-FLUSH-CLOSE",
                            $"[FLUSH-CLOSE] Closing depth {blockDepth}, stack now: {remainingStack}");
                    }
                    catch { }
                }

                string finalStack = openBlocks.Count > 0 ? string.Join(",", openBlocks.Reverse()) : "<empty>";
                try
                {
                    Compiler.Logging.Logger.LogComponent("COMPILER-DEBUG-RANGE",
                        $"[RANGE-END] i={i}, finalStack: {finalStack}");
                }
                catch { }

                return i;
            }

            ProcessRange(0, list.Count, -1);
        }

        // Renders the same output produced by WriteAllowedWithConversions into a string
        // using an in-memory buffer. This avoids duplicating the MemoryStream + StreamWriter
        // boilerplate in every concrete compiler while preserving exact textual output.
        protected string RenderAllowedToString<T>(IEnumerable<T>? items, Func<T, int>? depthSelector = null, Func<T, string>? textSelector = null)
        {
            if (items == null) return string.Empty;
            using var ms = new MemoryStream();
            // Use UTF8 without BOM when rendering to an in-memory buffer to avoid
            // injecting a byte-order-mark into the returned string. Also ensure
            // the temporary writer normalizes newlines to LF so downstream
            // callers see consistent line endings identical to the legacy Node
            // pipeline.
            using (var swTemp = new StreamWriter(ms, new System.Text.UTF8Encoding(false), 1024, true) { NewLine = "\n" })
            {
                // reuse the existing protected method which writes the properly converted lines
                this.WriteAllowedWithConversions(swTemp, items, depthSelector, textSelector);
                swTemp.Flush();
                ms.Position = 0;
                using var sr = new StreamReader(ms);
                return sr.ReadToEnd();
            }
        }

        // Remove invisible/formatting/control characters that should never appear in output
        private static string SanitizeForOutput(string? input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;

            var sb = new System.Text.StringBuilder(input.Length);
            foreach (var c in input)
            {
                // Always allow common whitespace characters
                if (c == '\r' || c == '\n' || c == '\t')
                {
                    sb.Append(c);
                    continue;
                }

                var category = char.GetUnicodeCategory(c);

                // Skip invisible/formatting chars (e.g., zero-width space/joiner, RTL/LTR marks)
                if (category == System.Globalization.UnicodeCategory.Format)
                {
                    continue;
                }

                // Skip control characters (except CR/LF/TAB handled above)
                if (category == System.Globalization.UnicodeCategory.Control)
                {
                    continue;
                }

                sb.Append(c);
            }

            return sb.ToString();
        }

        // StreamWriter instances are configured at call sites to use Unix newlines ("\n").
        // The previous SanitizingStreamWriter type only set NewLine and did not sanitize
        // content, so it was removed in favor of using StreamWriter directly.
    }
}
