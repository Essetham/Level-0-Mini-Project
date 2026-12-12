using System;
using UnityEngine;

namespace L0Demo.V14
{
    [Serializable]
    public class L0InteractionModuleEntry
    {
        public L0PopupModuleBase modulePrefab;
        [SerializeReference] public L0PopupModuleSettings moduleConfig;
        public L0ModuleTransformLayout moduleLayout = new L0ModuleTransformLayout();

        public L0InteractionModuleEntry Clone()
        {
            return new L0InteractionModuleEntry
            {
                modulePrefab = modulePrefab,
                moduleConfig = moduleConfig?.Clone(),
                moduleLayout = moduleLayout != null ? moduleLayout.Clone() : new L0ModuleTransformLayout(),
            };
        }
    }

    [CreateAssetMenu(fileName = "L0InteractionType", menuName = "Level 0/Interaction Type")]
    public class L0InteractionType : ScriptableObject
    {
        [Header("Template Config")]
        public L0PopupTemplateSettings templateConfig = new L0PopupTemplateSettings();

        [Header("Modules")]
        public L0InteractionModuleEntry[] modules = Array.Empty<L0InteractionModuleEntry>();
    }
}
