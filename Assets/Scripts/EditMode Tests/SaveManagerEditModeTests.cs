using NUnit.Framework;
using UnityEngine;

namespace EditModeTests
{
    public class SaveManagerEditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            SaveManager.DeleteSave();
            PlayerPrefs.DeleteKey("LevelUnbound_MusicVol");
            PlayerPrefs.DeleteKey("LevelUnbound_SFXVol");
            PlayerPrefs.Save();
        }

        [Test]
        public void HasSave_ReturnsFalse_BeforeSaving()
        {
            Assert.IsFalse(SaveManager.HasSave());
        }

        [Test]
        public void SaveAndLoad_RoundTrip_PreservesLastScene()
        {
            var data = new MasterSaveData { lastScene = "Inferno" };

            SaveManager.Save(data);
            MasterSaveData loaded = SaveManager.Load();

            Assert.IsNotNull(loaded);
            Assert.AreEqual("Inferno", loaded.lastScene);
        }

        [Test]
        public void DeleteSave_RemovesData()
        {
            SaveManager.Save(new MasterSaveData { lastScene = "Village" });
            Assert.IsTrue(SaveManager.HasSave());

            SaveManager.DeleteSave();

            Assert.IsFalse(SaveManager.HasSave());
            Assert.IsNull(SaveManager.Load());
        }

        [Test]
        public void VolumeSettings_ClampToValidRange()
        {
            SaveManager.SetMusicVolume(2.5f);
            SaveManager.SetSFXVolume(-1f);

            Assert.LessOrEqual(SaveManager.GetMusicVolume(), 1f);
            Assert.GreaterOrEqual(SaveManager.GetSFXVolume(), 0f);
        }
    }
}
