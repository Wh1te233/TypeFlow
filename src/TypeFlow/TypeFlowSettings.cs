using UnityModManagerNet;

namespace TypeFlow
{
    public sealed class TypeFlowSettings : UnityModManager.ModSettings
    {
        public bool ShowKeyOverlay = true;

        public override void Save(UnityModManager.ModEntry entry) => Save(this, entry);
    }
}
