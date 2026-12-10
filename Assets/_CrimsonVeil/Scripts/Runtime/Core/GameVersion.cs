using UnityEngine;

namespace CrimsonVeil.Core
{
    /// <summary>
    /// (v0.246.0, the user: "začni ty verze číslovat ať je vidět co je to za verzi. Ta verze bude propsaná i uvnitř hry v
    /// menu. To samé samozřejmě i ve verzi pro PC") The game's version as the menu shows it: "v0.246.0". It is the
    /// player's version (<see cref="Application.version"/>), which the editor stamps from the top section of CHANGELOG.md
    /// - the version of the commit the game was built from - at every build, for the phone and the PC alike
    /// (<c>CrimsonVeil.EditorTools.VersionStamp</c>).
    /// </summary>
    public static class GameVersion
    {
        public static string Number => Application.version;
        public static string Label => "v" + Number;
    }
}
