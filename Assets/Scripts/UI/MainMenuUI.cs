using UnityEngine;

namespace ActionPlatformer
{
    public sealed class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Button _continueButton;
        [SerializeField] private UnityEngine.UI.Button _levelOneButton;
        [SerializeField] private UnityEngine.UI.Button _levelTwoButton;
        [SerializeField] private UnityEngine.UI.Button _resetButton;
        [SerializeField] private TMPro.TMP_Text _levelOneLabel;
        [SerializeField] private TMPro.TMP_Text _levelTwoLabel;
        [SerializeField] private string _levelOneScene = "Level_01";
        [SerializeField] private string _levelTwoScene = "Level_02";
        private void OnEnable()
        {
            Cursor.lockState=CursorLockMode.None; Cursor.visible=true;
            _continueButton.onClick.AddListener(Continue);
            _levelOneButton.onClick.AddListener(LevelOne);
            _levelTwoButton.onClick.AddListener(LevelTwo);
            _resetButton.onClick.AddListener(ResetSave);
            SaveSystem.Changed += Refresh;
            Refresh();
        }
        private void OnDisable()
        {
            _continueButton.onClick.RemoveListener(Continue);
            _levelOneButton.onClick.RemoveListener(LevelOne);
            _levelTwoButton.onClick.RemoveListener(LevelTwo);
            _resetButton.onClick.RemoveListener(ResetSave);
            SaveSystem.Changed -= Refresh;
        }
        private void Refresh()
        {
            bool exists=SaveSystem.TryLoad(out var data);
            _continueButton.interactable=exists && Application.CanStreamedLevelBeLoaded(data.lastActiveScene);
            _levelOneLabel.text=exists && data.completedLevels.Contains(_levelOneScene) ? "Level 1   |   Completed" : "Level 1";
            _levelTwoLabel.text=exists && data.completedLevels.Contains(_levelTwoScene) ? "Level 2   |   Completed" : "Level 2";
        }
        private void Continue() { if (SaveSystem.TryLoad(out var data)) LevelSession.LoadLevel(data.lastActiveScene,true); }
        private void LevelOne() { LevelSession.LoadLevel(_levelOneScene,false); }
        private void LevelTwo() { LevelSession.LoadLevel(_levelTwoScene,false); }
        private void ResetSave() { SaveSystem.Reset(); }
    }
}
