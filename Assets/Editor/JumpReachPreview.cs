using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ShiftJam
{
    internal static class ReachEdits
    {
        public static bool AffectPath(ref ObjectChangeEventStream changes)
        {
            for(int i=0;i<changes.length;i++)
            {
                switch(changes.GetEventType(i))
                {
                    case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                    case ObjectChangeKind.ChangeGameObjectParent:
                    case ObjectChangeKind.ChangeGameObjectStructure:
                    case ObjectChangeKind.ChangeGameObjectStructureHierarchy:
                    case ObjectChangeKind.CreateGameObjectHierarchy:
                    case ObjectChangeKind.DestroyGameObjectHierarchy:
                    case ObjectChangeKind.UpdatePrefabInstances:
                    case ObjectChangeKind.ChangeScene:
                        return true;
                    case ObjectChangeKind.ChangeAssetObjectProperties:
                        changes.GetChangeAssetObjectPropertiesEvent(i,out var edit);
                        var asset=EditorUtility.EntityIdToObject(edit.instanceId);
                        if(asset is MovementSettings || asset is BarSettings || asset is Mesh) return true;
                        break;
                }
            }
            return false;
        }
    }

    /// Scene-view measurements only. All distances are in world units.
    public sealed class JumpReachPreview : EditorWindow
    {
        public sealed class Arc
        {
            public Vector3[] path;
            public float seconds, apex, distance, needed;
            public bool crosses;
            public string obstacle;
            public string Summary => obstacle != null ? "Contact with "+obstacle :
                !crosses ? "No descending crossing" :
                distance+.001f < needed ? $"Short by {needed-distance:F2} m" :
                $"Spare range {distance-needed:F2} m";
        }

        // Full-speed, straight takeoff. Apply the same discrete velocity update as PlayerMotor.
        public static Arc Simulate(MovementSettings s, Vector3 start, Vector3 target, float speed,
            float scale, int hz, int releaseFrame, bool collisions, float radius, float height, int mask)
        {
            var flat=Vector3.ProjectOnPlane(target-start, Vector3.up);
            var a=new Arc {needed=flat.magnitude};
            var points=new List<Vector3>{start};
            var dir=flat.normalized;
            float gravity=s.gravity*scale,dt=1f/hz;
            float dy=Mathf.Sqrt(2f*gravity*Mathf.Max(.01f,s.jumpHeight*scale));
            float r=radius*scale,skin=.005f*scale;
            Vector3 bottom=Vector3.up*(r+skin),top=Vector3.up*(height*scale-r+skin);
            Vector3 prev=start;
            if(collisions && Physics.CheckCapsule(start+bottom,start+top,r,mask,QueryTriggerInteraction.Ignore))
                a.obstacle="starting overlap";
            for(int i=0;i<hz*8 && a.obstacle==null;i++)
            {
                if(i==releaseFrame && dy>0) dy*=s.jumpCutMultiplier;
                dy=PlayerMotor.VerticalStep(dy,gravity,s.FallShare,s.maxFallSpeed*scale,dt);
                Vector3 delta=(dir*(speed*scale)+Vector3.up*dy)*dt;
                float part=1f;
                if(dy<=0 && prev.y>=target.y && prev.y+delta.y<=target.y)
                {
                    part=delta.y==0 ? 0 : Mathf.Clamp01((target.y-prev.y)/delta.y);
                    a.crosses=true;
                }
                if(collisions && delta.sqrMagnitude>0 && Physics.CapsuleCast(prev+bottom,prev+top,r,delta.normalized,
                    out RaycastHit hit,delta.magnitude*part,mask,QueryTriggerInteraction.Ignore))
                {
                    part=hit.distance/delta.magnitude;
                    a.crosses=false;
                    a.obstacle=hit.collider.name;
                }
                prev+=delta*part;
                points.Add(prev);
                a.seconds=(i+part)*dt;
                a.apex=Mathf.Max(a.apex,prev.y-start.y);
                if(a.crosses || a.obstacle!=null || (dy<0 && prev.y<target.y))break;
            }
            a.distance=Vector3.ProjectOnPlane(prev-start,Vector3.up).magnitude;
            a.path=points.ToArray();
            return a;
        }

        [MenuItem("Shift Jam/Device Lab/Jump Reach Preview")]
        static void Open()=>GetWindow<JumpReachPreview>("Jump reach");
        [SerializeField] Vector3 start,target=Vector3.forward*6;
        [SerializeField] float scale=1,radius=.3f,height=1.8f;
        [SerializeField] bool collisions=true,cut;
        [SerializeField] int frames=6,rate=1;
        static readonly int[] Rates={30,60,120,144};
        static readonly string[] RateLabels={"30","60","120","144"};
        readonly Color[] ink={new Color(.18f,.9f,.96f),new Color(1,.72f,.18f)};
        int pick;
        Arc[] arcs;
        MovementSettings settings;
        void OnEnable()
        {
            settings=AssetDatabase.LoadAssetAtPath<MovementSettings>("Assets/_Game/Data/MovementSettings.asset");
            ObjectChangeEvents.changesPublished+=OnEdits;
            SceneView.duringSceneGui+=Scene;
            Recalculate();
        }
        void OnDisable()
        {
            ObjectChangeEvents.changesPublished-=OnEdits;
            EditorApplication.update-=Recalculate;
            SceneView.duringSceneGui-=Scene;
            SceneView.RepaintAll();
        }
        void OnEdits(ref ObjectChangeEventStream changes)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || !ReachEdits.AffectPath(ref changes))return;
            EditorApplication.update-=Recalculate;
            EditorApplication.update+=Recalculate;
        }
        void Recalculate()
        {
            EditorApplication.update-=Recalculate;
            arcs=null;
            if(settings && settings.gravity>0 && Vector3.ProjectOnPlane(target-start,Vector3.up).sqrMagnitude>.0001f)
            {
                Physics.SyncTransforms();
                Arc Make(float speed)=>Simulate(settings,start,target,speed,scale,Rates[rate],cut?frames:-1,
                    collisions,radius,height,Physics.DefaultRaycastLayers);
                arcs=new[]{Make(settings.Walk),Make(settings.Sprint)};
            }
            SceneView.RepaintAll();Repaint();
        }
        void OnGUI()
        {
            EditorGUILayout.LabelField("Jump reach    /    straight run-up",EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if(GUILayout.Button(pick==1?"Cancel start":"Pick takeoff"))pick=pick==1?0:1;
            if(GUILayout.Button(pick==2?"Cancel target":"Pick landing"))pick=pick==2?0:2;
            if(GUILayout.Button("Swap")){(start,target)=(target,start);pick=0;Recalculate();}
            EditorGUILayout.EndHorizontal();
            if(pick!=0)EditorGUILayout.HelpBox("Click a solid surface in Scene view. Escape cancels.",MessageType.Info);
            EditorGUI.BeginChangeCheck();
            settings=(MovementSettings)EditorGUILayout.ObjectField("Settings",settings,typeof(MovementSettings),false);
            start=EditorGUILayout.Vector3Field("Takeoff at feet",start);
            target=EditorGUILayout.Vector3Field("Landing surface",target);
            scale=Mathf.Clamp(EditorGUILayout.FloatField("Body scale",scale),.05f,100);
            rate=EditorGUILayout.Popup("Steps per second",rate,RateLabels);
            cut=EditorGUILayout.Toggle("Release early",cut);
            if(cut)frames=EditorGUILayout.IntSlider("Held frames",frames,0,Rates[rate]);
            collisions=EditorGUILayout.Toggle("Sweep capsule",collisions);
            if(collisions)
            {
                radius=Mathf.Max(.01f,EditorGUILayout.FloatField("Radius at scale 1",radius));
                height=Mathf.Max(2*radius,EditorGUILayout.FloatField("Height at scale 1",height));
            }
            bool changed=EditorGUI.EndChangeCheck();
            if(GUILayout.Button("Refresh paths")||changed)Recalculate();
            if(arcs==null){EditorGUILayout.HelpBox("Choose movement settings and distinct horizontal positions.",MessageType.Info);return;}
            EditorGUILayout.LabelField($"Gap {arcs[0].needed:F2} m    •    Rise {target.y-start.y:F2} m");
            for(int i=0;i<2;i++)
            {
                var a=arcs[i];var style=new GUIStyle(EditorStyles.boldLabel);style.normal.textColor=ink[i];
                EditorGUILayout.LabelField((i==0?"Walk":"Sprint")+"   /   "+a.Summary,style);
                EditorGUILayout.LabelField($"{a.distance:F2} m across    {a.apex:F2} m up    {a.seconds:F2} s");
            }
            EditorGUILayout.HelpBox("Spare range is measured at landing height. Check the platform extends to the arc endpoint. Assumes full speed and a held direction. No steering, special jumps or moving surfaces. Capsule dimensions are estimates.",MessageType.None);
        }
        void Scene(SceneView view)
        {
            Event e=Event.current;
            if(pick!=0 && !e.alt)
            {
                if(e.type==EventType.Layout)HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
                if(e.type==EventType.KeyDown && e.keyCode==KeyCode.Escape){pick=0;e.Use();Repaint();}
                if(e.type==EventType.MouseDown && e.button==0)
                {
                    Physics.SyncTransforms();
                    if(Physics.Raycast(HandleUtility.GUIPointToWorldRay(e.mousePosition),out RaycastHit hit,
                        Mathf.Infinity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {
                        if(pick==1)start=hit.point;else target=hit.point;
                        pick=0;Recalculate();
                    }
                    e.Use();
                }
            }
            if(e.type!=EventType.Repaint || arcs==null)return;
            Handles.DrawDottedLine(start,target,5);
            Handles.Label(start,"Takeoff");Handles.Label(target,"Target");
            for(int i=0;i<2;i++)using(new Handles.DrawingScope(ink[i]))
            {
                var a=arcs[i];var end=a.path[a.path.Length-1];
                if(a.path.Length>1)Handles.DrawAAPolyLine(4,a.path);
                Handles.DrawWireDisc(end,Vector3.up,radius*scale);
                Handles.Label(end+Vector3.up*scale*(.25f+i*.35f),(i==0?"Walk  ":"Sprint  ")+a.Summary);
            }
        }
    }
}
