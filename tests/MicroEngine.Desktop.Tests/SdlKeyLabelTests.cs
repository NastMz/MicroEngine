using MicroEngine.Sdl;

namespace MicroEngine.Desktop.Tests;

/// <summary>
/// The label a character key gets from the two keycodes SDL's keymap gives its key, without and with Shift. On
/// Windows SDL builds that keymap with ToUnicode, whose dead-key state other processes reading the layout at the same
/// moment share: an entry can come back as U+FFFD (two characters) or as a letter composed with someone's accent.
/// </summary>
[TestClass]
public sealed class SdlKeyLabelTests
{
    [TestMethod]
    [DataRow('a', 'A', "A")]
    [DataRow('q', 'Q', "Q")]          // AZERTY: the key in A's place
    [DataRow('ñ', 'Ñ', "Ñ")]          // Spanish layouts
    [DataRow('z', 'Z', "Z")]
    [DataRow(';', ':', ";")]          // a symbol prints itself, whatever Shift gives
    [DataRow('1', '!', "1")]
    [DataRow('´', '¨', "´")]          // a dead key
    public void A_character_key_is_labelled_by_what_it_types(char unshifted, char shifted, string label) =>
        Assert.AreEqual(label, SdlInput.LabelOf(unshifted, shifted));

    [TestMethod]
    [DataRow(0xFFFD, 'S', DisplayName = "unshifted entry is two characters")]
    [DataRow('s', 0xFFFD, DisplayName = "shifted entry is two characters")]
    [DataRow('ú', 'U', DisplayName = "unshifted entry composed with an acute")]
    [DataRow('u', 'Ú', DisplayName = "shifted entry composed with an acute")]
    [DataRow('i', 'Ï', DisplayName = "shifted entry composed with a diaeresis")]
    [DataRow(0xFFFD, 0xFFFD, DisplayName = "both entries are two characters")]
    public void A_keymap_entry_another_process_disturbed_gives_no_label(int unshifted, int shifted) =>
        Assert.IsNull(SdlInput.LabelOf((uint)unshifted, (uint)shifted), "the engine names the key instead of drawing '?' or a wrong letter");

    [TestMethod]
    [DataRow(0x20u)]          // Space
    [DataRow(0x0Du)]          // Enter
    [DataRow(0x7Fu)]          // Delete
    [DataRow(0x40000050u)]    // Left: a scancode, not a character
    [DataRow(0u)]
    public void Keys_that_type_no_printable_character_are_left_to_the_engine(uint unshifted) =>
        Assert.IsNull(SdlInput.LabelOf(unshifted, unshifted));
}
