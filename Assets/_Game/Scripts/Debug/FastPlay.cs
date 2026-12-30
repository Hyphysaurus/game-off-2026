#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    /// <summary>
    /// Play starts without loading every script again (D-0654). That load froze the editor for about 30 s at each Play: the scripts, and then
    /// each editor tool in the project setting itself up anew. Without it, what the game's classes keep in static fields would live on from one
    /// Play to the next, so just before Play they are put back to what they start with. Off: Shift Jam > Fast Play. In the editor only.
    /// </summary>
    public static class FastPlay
    {
        private const string Menu = "Shift Jam/Fast Play (no script reload at the start)";
        private const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>Play leaves the scripts loaded.</summary>
        public static bool On => EditorSettings.enterPlayModeOptionsEnabled && (EditorSettings.enterPlayModeOptions & EnterPlayModeOptions.DisableDomainReload) != 0;

        [MenuItem(Menu)] private static void Switch() => Set(!On);
        [MenuItem(Menu, true)] private static bool Tick() { UnityEditor.Menu.SetChecked(Menu, On); return !EditorApplication.isPlayingOrWillChangePlaymode; }

        internal static void Set(bool on) { EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = on ? EnterPlayModeOptions.DisableDomainReload : EnterPlayModeOptions.None; }

        [InitializeOnLoadMethod] private static void Watch() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.ExitingEditMode && On) Fresh(); };

        /// <summary>Every static field of the game's classes as a newly loaded script has it. Returns what was done, for a check.</summary>
        internal static string Fresh()
        {
            int types = 0, fields = 0; var wrong = new List<string>();
            foreach (Type t in typeof(FastPlay).Assembly.GetTypes())
            {
                if (t.Namespace == null || !t.Namespace.StartsWith("ShiftJam") || t.ContainsGenericParameters || t.IsEnum || t.IsInterface || Editors(t)) continue;
                FieldInfo[] own = t.GetFields(Statics).Where(f => !f.IsLiteral && !f.Name.StartsWith("<>")).ToArray(); if (own.Length == 0 || t.Name.StartsWith("<")) continue;
                try
                {
                    // a readonly list stays the same list (compiled code may hold on to it): only what is in it goes back
                    var kept = own.Where(f => f.IsInitOnly).Select(f => (f, was: f.GetValue(null))).ToArray();
                    foreach (FieldInfo f in own) if (!f.IsInitOnly) { f.SetValue(null, f.FieldType.IsValueType ? Activator.CreateInstance(f.FieldType) : null); fields++; }
                    if (t.TypeInitializer != null) t.TypeInitializer.Invoke(null, null);
                    foreach (var (f, was) in kept) { if (was == null || f.FieldType.IsValueType || was is string) continue; object now = f.GetValue(null); if (ReferenceEquals(now, was)) continue; Refill(was, now); f.SetValue(null, was); }
                    types++;
                }
                catch (Exception e) { wrong.Add($"{t.Name}: {(e.InnerException ?? e).GetType().Name} {(e.InnerException ?? e).Message}"); }
            }
            if (wrong.Count > 0) Debug.LogWarning($"[Fast Play] {wrong.Count} classes keep what they had: {string.Join("; ", wrong.Take(12))}");
            return $"{types} classes, {fields} fields fresh, {wrong.Count} not: {string.Join("; ", wrong)}";
        }

        /// <summary>Classes that hang on the editor itself are left alone: they would hang on twice.</summary>
        private static bool Editors(Type t)
        {
            for (Type at = t; at != null; at = at.DeclaringType)
            {
                if (at.IsDefined(typeof(InitializeOnLoadAttribute), false) || typeof(EditorWindow).IsAssignableFrom(at) || typeof(UnityEditor.Editor).IsAssignableFrom(at)) return true;
                if (at.GetMethods(Statics).Any(m => m.IsDefined(typeof(InitializeOnLoadMethodAttribute), false))) return true;
            }
            return false;
        }

        private static void Refill(object old, object fresh)
        {
            if (old is Array a && fresh is Array b) { if (a.Rank == 1 && b.Rank == 1 && a.Length == b.Length) Array.Copy(b, a, a.Length); return; }
            if (old is IDictionary d && fresh is IDictionary e) { if (d.IsReadOnly) return; d.Clear(); foreach (DictionaryEntry x in e) d.Add(x.Key, x.Value); return; }
            if (old is IList l && fresh is IList m) { if (l.IsReadOnly || l.IsFixedSize) return; l.Clear(); foreach (object x in m) l.Add(x); return; }
            Type t = old.GetType(); MethodInfo clear = t.GetMethod("Clear", Type.EmptyTypes); if (clear == null || !(old is IEnumerable) || t.Namespace == null || !t.Namespace.StartsWith("System.Collections")) return;
            clear.Invoke(old, null); MethodInfo all = t.GetMethod("UnionWith"); if (all != null) all.Invoke(old, new[] { fresh });
        }
    }
}
#endif
