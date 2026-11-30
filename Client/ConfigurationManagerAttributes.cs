namespace DamageableWeapons.Client;

// Read by BepInEx ConfigurationManager (F12) through reflection, matched by field name. Advanced settings show only
// with "Advanced settings" ticked in F12; they still work from the config file. Order: higher shows first in a section.
#pragma warning disable 0649
internal sealed class ConfigurationManagerAttributes
{
    public int? Order;
    public bool? IsAdvanced;
}
#pragma warning restore 0649
