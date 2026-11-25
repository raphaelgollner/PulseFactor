using NUnit.Framework;

namespace PulseFactor.Tests
{
    public class MusicTagsTests
    {
        [Test]
        public void Sector_comes_from_the_file_name()
        {
            Assert.IsTrue(MusicTags.PlaysIn("13. Echoes from the Station - Aster", "aster"));
            Assert.IsFalse(MusicTags.PlaysIn("13. Echoes from the Station - Aster", "venera"));
        }

        [Test]
        public void One_track_can_belong_to_several_sectors()
        {
            const string rift = "30. Stellar Rift - Cinturao - Centaurus - Venera";
            Assert.IsTrue(MusicTags.PlaysIn(rift, "cinturao"));
            Assert.IsTrue(MusicTags.PlaysIn(rift, "centaurus"));
            Assert.IsTrue(MusicTags.PlaysIn(rift, "venera"));
            Assert.IsFalse(MusicTags.PlaysIn(rift, "aster"));
        }

        [Test]
        public void Glacius_plays_in_glacio_and_accents_do_not_matter()
        {
            Assert.IsTrue(MusicTags.PlaysIn("8. Lost Star System - Glacius", "glacio"));
            Assert.IsTrue(MusicTags.PlaysIn("2. Entering the Void - Cinturão", "cinturao"));
        }

        [Test]
        public void Menu_track_is_tagged()
        {
            Assert.IsTrue(MusicTags.IsMenu("10. Edge of the Galaxy - Menu"));
            Assert.IsFalse(MusicTags.IsMenu("13. Echoes from the Station - Aster"));
            Assert.IsFalse(MusicTags.PlaysIn("10. Edge of the Galaxy - Menu", "aster"));
        }
    }
}
