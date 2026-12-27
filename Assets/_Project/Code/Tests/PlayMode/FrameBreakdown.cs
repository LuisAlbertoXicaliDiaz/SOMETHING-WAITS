#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace SomethingWaits.Tests.PlayMode
{
    /// <summary>
    /// Graba unos fotogramas con el Profiler del editor y reparte tiempo y memoria del hilo principal por muestra.
    /// Lo marcado [editor] no existe en el juego compilado.
    /// </summary>
    internal static class FrameBreakdown
    {
        private const int TopTime = 40, TopMemory = 30;
        private const string Alloc = "GC.Alloc";

        private sealed class Row
        {
            public double Total, Self, Calls, Memory, SelfMemory;
        }

        private sealed class Data
        {
            public readonly Dictionary<(string name, bool editor), Row> Names = new();
            /// <summary>Memoria propia según quién llama (la muestra y sus dos padres).</summary>
            public readonly Dictionary<(string path, bool editor), Row> Paths = new();
            public readonly HashSet<int> CollectFrames = new();
            public double CollectTime;
        }

        internal static IEnumerator Record(int frames, StringBuilder report, string title)
        {
            bool enabled = ProfilerDriver.enabled, profileEditor = ProfilerDriver.profileEditor;
            try
            {
                ProfilerDriver.enabled = false;
                ProfilerDriver.ClearAllFrames();
                ProfilerDriver.profileEditor = false;
                ProfilerDriver.enabled = true;
                // Uno de más: el primero puede quedar a medias.
                for (int i = 0; i <= frames; i++) yield return null;
                ProfilerDriver.enabled = false;
                yield return null;
                Write(report, title, frames);
            }
            finally
            {
                ProfilerDriver.profileEditor = profileEditor;
                ProfilerDriver.enabled = enabled;
            }
        }

        private static void Write(StringBuilder report, string title, int frames)
        {
            var data = new Data();
            int count = 0;
            int last = ProfilerDriver.lastFrameIndex;
            if (last >= 0)
            {
                for (int frame = Math.Max(ProfilerDriver.firstFrameIndex, last - frames + 1); frame <= last; frame++)
                {
                    // Hilo 0: el principal.
                    using var view = ProfilerDriver.GetHierarchyFrameDataView(frame, 0, HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName,
                        HierarchyFrameDataView.columnDontSort, false);
                    if (view == null || !view.valid) continue;
                    count++;
                    var children = new List<int>();
                    view.GetItemChildren(view.GetRootItemID(), children);
                    foreach (int child in children) Visit(view, child, frame, false, null, null, new HashSet<string>(), data);
                }
            }

            report.AppendLine().AppendLine($"=== {title}: desglose del hilo principal ({count} fotogramas, media por fotograma) ===");
            if (count == 0)
            {
                report.AppendLine("El Profiler no grabó ningún fotograma.");
                return;
            }

            string Time(Row r) => Text($"propio {r.Self / count,8:0.000} ms  total {r.Total / count,8:0.000} ms  llamadas {r.Calls / count,7:0.0}");
            string Name((string name, bool editor) key) => key.editor ? $"[editor] {key.name}" : key.name;

            report.AppendLine($"--- {TopTime} muestras con más tiempo propio ---");
            foreach (var p in data.Names.OrderByDescending(p => p.Value.Self).Take(TopTime))
                report.AppendLine(Text($"{Time(p.Value)}  gc {p.Value.Memory / count,8:0} B  {Name(p.Key)}"));

            report.AppendLine($"--- {TopMemory} con más memoria propia (B) ---");
            foreach (var p in data.Paths.Where(p => p.Value.SelfMemory > 0).OrderByDescending(p => p.Value.SelfMemory).Take(TopMemory))
                report.AppendLine(Text($"{p.Value.SelfMemory / count,10:0} B  {Name(p.Key)}"));

            report.AppendLine("--- scripts, por tiempo total ---");
            foreach (var p in data.Names.Where(p => IsScript(p.Key.name)).OrderByDescending(p => p.Value.Total))
                report.AppendLine(Text($"{Time(p.Value)}  gc {p.Value.Memory / count,8:0} B  {Name(p.Key)}"));

            int collects = data.CollectFrames.Count;
            report.AppendLine(Text($"--- GC.Collect: {collects} de {count} fotogramas, {(collects > 0 ? data.CollectTime / collects : 0):0.000} ms de media en ellos, {data.CollectTime:0.000} ms en total ---"));
        }

        private static void Visit(HierarchyFrameDataView view, int item, int frame, bool editor, string parent, string grandparent,
            HashSet<string> open, Data data)
        {
            string name = view.GetItemName(item);
            editor = name != "PlayerLoop" && (editor || IsEditor(name));
            double total = view.GetItemColumnDataAsDouble(item, HierarchyFrameDataView.columnTotalTime);
            double memory = view.GetItemColumnDataAsDouble(item, HierarchyFrameDataView.columnGcMemory);

            var children = new List<int>();
            view.GetItemChildren(item, children);
            // GC.Alloc es un hijo más: su memoria se le cuenta a quien la pide.
            double selfMemory = memory;
            foreach (int child in children)
                if (view.GetItemName(child) != Alloc)
                    selfMemory -= view.GetItemColumnDataAsDouble(child, HierarchyFrameDataView.columnGcMemory);

            if (!data.Names.TryGetValue((name, editor), out var row)) data.Names[(name, editor)] = row = new Row();
            row.Self += view.GetItemColumnDataAsDouble(item, HierarchyFrameDataView.columnSelfTime);
            row.Calls += view.GetItemColumnDataAsDouble(item, HierarchyFrameDataView.columnCalls);
            // En las recursivas el total y la memoria solo se suman en la aparición de más arriba.
            bool outer = open.Add(name);
            if (outer)
            {
                row.Total += total;
                row.Memory += memory;
                if (name == "GC.Collect")
                {
                    data.CollectFrames.Add(frame);
                    data.CollectTime += total;
                }
            }

            if (name != Alloc && selfMemory > 0)
            {
                var key = ($"{name}  <  {parent ?? "-"}  <  {grandparent ?? "-"}", editor);
                if (!data.Paths.TryGetValue(key, out var path)) data.Paths[key] = path = new Row();
                path.SelfMemory += selfMemory;
            }

            foreach (int child in children) Visit(view, child, frame, editor, name, parent, open, data);
            if (outer) open.Remove(name);
        }

        private static bool IsEditor(string name) =>
            name == "EditorLoop" || name.StartsWith("GameView", StringComparison.Ordinal) ||
            name.StartsWith("GUIView", StringComparison.Ordinal) || name.Contains("Application.TickSceneTracker");

        private static bool IsScript(string name) =>
            name.EndsWith("Update()", StringComparison.Ordinal) || name.EndsWith("OnGUI()", StringComparison.Ordinal) ||
            name.Contains(" [Coroutine: ") || name.Contains("[Invoke]");

        private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
    }
}
#endif
