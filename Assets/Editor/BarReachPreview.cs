using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

namespace ShiftJam
{
    // Editor only. Simulate independent departures, never touch the active player.
    public sealed class BarReachPreview : EditorWindow
    {
        public sealed class Result
        {
            public MonkeyBars origin, target;
            public int start, end;
            public float seconds;
            public bool thrown;
            public Vector3[] path;
            public string note;
            public Color Tint => !target ? new Color(1,.38f,.26f) :
                thrown ? new Color(1,.78f,.23f) : new Color(.19f,.92f,.72f);
        }

        public static Result Trace(MonkeyBars row, int index, int direction,
            BarSettings settings, float gravity, float scale, float speed, bool sprint, bool jump)
        {
            var swing = new BarMotion(settings,gravity) {Scale=scale};
            var facing = row.Ahead(index)*direction;
            var middle = row.At(index)-Vector3.up*((settings.hang-BarMotion.Waist)*scale);
            swing.Take(row,index,middle,facing*(speed*scale),facing);
            var path = new List<Vector3> {middle};
            var result = new Result {origin=row,start=index,note="No catch in 3 s"};
            for (int frame=1; frame<=360; ++frame)
            {
                if (jump && swing.OnTime && !result.thrown) swing.Press();
                var did=swing.Step(facing,sprint,1f/120);
                result.seconds=frame/120f;
                if (frame%3==0 || did!=BarMotion.Did.Nothing) path.Add(swing.Middle);
                if (did==BarMotion.Did.Threw) result.thrown=true;
                if (did==BarMotion.Did.LeaptOff) {result.note="Jump leaves row";break;}
                if (did!=BarMotion.Did.Grabbed) continue;
                result.target=swing.Row;
                result.end=swing.Bar;
                result.note=(result.thrown?"Jump":"Auto")+" to "+(swing.Row==row?"":swing.Row.name+" ")+(swing.Bar+1);
                break;
            }
            result.path=path.ToArray();
            return result;
        }

        [MenuItem("Shift Jam/Device Lab/Bar Reach Preview")]
        static void Open() => GetWindow<BarReachPreview>("Bar reach");
        readonly List<Result> results=new List<Result>();
        Vector2 scroll;
        bool sprint, jump, reverse, labels=true;
        float speed=5, scale=1;
        int focus=-1;
        MonkeyBars row;
        void OnEnable() {ObjectChangeEvents.changesPublished+=OnEdits; SceneView.duringSceneGui+=Draw; SelectionChanged(); Selection.selectionChanged+=SelectionChanged;}
        void OnDisable() {ObjectChangeEvents.changesPublished-=OnEdits; SceneView.duringSceneGui-=Draw; Selection.selectionChanged-=SelectionChanged; SceneView.RepaintAll();}
        bool stale;
        void OnEdits(ref ObjectChangeEventStream changes)
        {
            if(results.Count==0 || EditorApplication.isPlayingOrWillChangePlaymode || !ReachEdits.AffectPath(ref changes))return;
            ResetResults();
            stale=true;
            Repaint();
        }
        void SelectionChanged()
        {
            var t=Selection.activeTransform;
            if(t && t.GetComponentInParent<MonkeyBars>() is MonkeyBars found) {row=found;ResetResults(); Repaint();}
        }
        void ResetResults() {stale=false;results.Clear();focus=-1;SceneView.RepaintAll();}
        void OnGUI()
        {
            EditorGUILayout.LabelField("Monkey bars  /  single transfers",EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            row=(MonkeyBars)EditorGUILayout.ObjectField("Row",row,typeof(MonkeyBars),true);
            var bars=AssetDatabase.LoadAssetAtPath<BarSettings>("Assets/_Game/Resources/Bars.asset");
            var move=AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Game/Data/MovementSettings.asset");
            if(!row || !row.isActiveAndEnabled || row.Count<2 || !bars || !move || !bars.on)
            {
                if(results.Count>0) ResetResults();
                EditorGUI.EndChangeCheck();
                EditorGUILayout.HelpBox("Select an active row with at least two bars. Check Bars and MovementSettings assets.",MessageType.Info);
                return;
            }
            sprint=EditorGUILayout.Toggle("Sprint",sprint);
            jump=EditorGUILayout.Toggle("Jump when ready",jump);
            reverse=EditorGUILayout.Toggle("Reverse",reverse);
            speed=EditorGUILayout.Slider("Entry speed",speed,0,bars.fastest);
            scale=EditorGUILayout.Slider("Body scale",scale,.25f,2);
            if(EditorGUI.EndChangeCheck()) ResetResults();
            if(stale)EditorGUILayout.HelpBox("Scene or settings changed. Run the preview again.",MessageType.Info);
            if(GUILayout.Button("Preview transfers in Scene view"))
            {
                ResetResults();
                Physics.SyncTransforms();
                for(int i=0;i<row.Count-1;i++)
                    results.Add(Trace(row,reverse?row.Count-1-i:i,reverse?-1:1,bars,move.gravity,scale,speed,sprint,jump));
                SceneView.RepaintAll();
            }
            EditorGUILayout.HelpBox("Each bar starts at the bottom of its swing with the same entry speed. Paths follow the waist. Jump checks line of sight. Refresh after editing the scene.",MessageType.None);
            if(GUILayout.Toggle(labels,"Scene labels")!=labels){labels=!labels;SceneView.RepaintAll();}
            if(results.Count==0)return;
            if(GUILayout.Button("Show all")) {focus=-1;SceneView.RepaintAll();}
            scroll=EditorGUILayout.BeginScrollView(scroll);
            for(int i=0;i<results.Count;i++)
            {
                Result r=results[i];
                var old=GUI.backgroundColor;GUI.backgroundColor=r.Tint;
                if(GUILayout.Button($"Bar {r.start+1}    {r.note}    {r.seconds:F2} s"))
                {
                    focus=i;
                    var bounds=new Bounds(row.At(r.start),Vector3.one*scale);
                    foreach(var point in r.path) bounds.Encapsulate(point);
                    if(r.target && r.end<r.target.Count) bounds.Encapsulate(r.target.At(r.end));
                    bounds.Expand(scale);
                    if(SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.Frame(bounds,false);
                    SceneView.RepaintAll();
                }
                GUI.backgroundColor=old;
            }
            EditorGUILayout.EndScrollView();
        }
        void Draw(SceneView view)
        {
            if(!row || !row.isActiveAndEnabled || Event.current.type!=EventType.Repaint)return;
            for(int i=0;i<results.Count;i++)
            {
                if(focus>=0 && i!=focus)continue;
                var r=results[i];if(r.start>=row.Count)continue;
                var a=row.At(r.start);
                using(new Handles.DrawingScope(r.Tint))
                {
                    Handles.DrawAAPolyLine(3f,r.path);
                    Handles.DrawWireDisc(a,Vector3.up,.14f);
                    if(r.target && r.end<r.target.Count)
                        Handles.DrawDottedLine(r.path[r.path.Length-1],r.target.At(r.end),4f);
                    if(labels) Handles.Label(a+Vector3.up*(i%2==0?.35f:.85f),$"{r.start+1}  {r.note}");
                }
            }
        }
    }
}
