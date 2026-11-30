namespace DamageableWeapons.Client.Visuals;

internal static class Constants
{
    internal static class ImpactEffects
    {
        internal const string FieldEffectsDict = "_dict";
    }

    internal static class HollywoodFxBridge
    {
        internal const string TypeImpactStatic = "HollywoodFX.ImpactStatic";
        internal const string TypeImpactController = "HollywoodFX.ImpactController";
        internal const string TypeImpactKinetics = "HollywoodFX.ImpactKinetics";
        internal const string TypeBulletKinetics = "HollywoodFX.BulletKinetics";
        internal const string TypeGameWorldAwakePrefixPatch = "HollywoodFX.Patches.GameWorldAwakePrefixPatch";

        internal const string FieldKinetics = "Kinetics";
        internal const string FieldIsHideout = "IsHideout";
        internal const string FieldBullet = "Bullet";

        internal const string MethodUpdate = "Update";
        internal const string MethodEmit = "Emit";

        internal const string PropertyInstance = "Instance";
    }
}
