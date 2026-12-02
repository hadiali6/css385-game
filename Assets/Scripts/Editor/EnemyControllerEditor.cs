using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace ActionPlatformer.Editor
{
    [CustomEditor(typeof(EnemyController)), CanEditMultipleObjects]
    public sealed class EnemyControllerEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var behavior = new Label();
            var phase = new Label();
            var memory = new Label();
            root.Add(behavior); root.Add(phase); root.Add(memory);
            root.schedule.Execute(() =>
            {
                var enemy = target as EnemyController;
                if (enemy == null) return;
                behavior.text = "Behavior: " + enemy.Behavior;
                phase.text = "Combat / animation phase: " + enemy.State;
                memory.text = "Visible: " + enemy.TargetVisible + " | Investigating: " + enemy.IsInvestigating;
            }).Every(200);
            InspectorElement.FillDefaultInspector(root, serializedObject, this);
            return root;
        }
    }
}
