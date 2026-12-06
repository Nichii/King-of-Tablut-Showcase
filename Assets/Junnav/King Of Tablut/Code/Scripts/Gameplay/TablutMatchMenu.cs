using Junnav.KingOfTablut.Gameplay;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Junnav.KingOfTablut
{
    public class TablutMatchMenu : MonoBehaviour
    {
        internal enum Screen
        {
            Start,
            ChooseSide,
            Match,
            Pause,
            Tutorial,
            Result
        }

        [SerializeField] private GameObject backdrop;
        [SerializeField] private TablutMenuView desktopView;
        [SerializeField] private TablutMenuView compactView;
        [SerializeField] private TablutResponsiveUI responsiveUI;

        private TablutMatchController match;
        private TablutMatchHud matchHud;
        private TablutMenuView activeView;
        private Screen screen;
        private Screen tutorialReturn;
        private int tutorialPage;

        public bool IsPlaying => screen == Screen.Match;

        internal void Bind(TablutMatchController controller, TablutMatchHud hud)
        {
            match = controller;
            matchHud = hud;
            desktopView.Bind(this);
            compactView.Bind(this);
            SetCompact(false);
            responsiveUI.Bind(this, hud);
            Show(Screen.Start);
        }

        internal void SetCompact(bool compact)
        {
            TablutMenuView nextView = compact ? compactView : desktopView;
            if (activeView == nextView)
            {
                return;
            }

            // Keep the screen and lesson index when the player resizes or rotates the game.
            desktopView.gameObject.SetActive(!compact);
            compactView.gameObject.SetActive(compact);
            activeView = nextView;
            Show(screen);
        }

        public void OpenPause()
        {
            if (IsPlaying)
            {
                Show(Screen.Pause);
            }
        }

        internal void ShowResult(GameState outcome)
        {
            bool defendersWon = outcome == GameState.WhiteWon;
            desktopView.SetResult(defendersWon);
            compactView.SetResult(defendersWon);
            Show(Screen.Result);
        }

        internal void ReturnToStart() => Show(Screen.Start);

        internal void ExitGame() => Application.Quit();

        internal void OpenSidePicker() => Show(Screen.ChooseSide);

        internal void CloseSidePicker() => Show(Screen.Start, focusComputer: true);

        internal void StartMatch(TablutPlayer? computerSide)
        {
            Show(Screen.Match);
            match.StartMatch(computerSide);
        }

        internal void ResumeMatch()
        {
            Show(Screen.Match);
            match.ResumeMatch();
        }

        internal void RestartMatch()
        {
            Show(Screen.Match);
            match.RestartMatch();
        }

        internal void OpenTutorial()
        {
            tutorialReturn = screen;
            tutorialPage = 0;
            Show(Screen.Tutorial);
        }

        internal void PreviousPage()
        {
            if (tutorialPage == 0)
            {
                Show(tutorialReturn);
                return;
            }

            activeView.ShowPage(--tutorialPage);
        }

        internal void NextPage()
        {
            if (tutorialPage == activeView.TutorialPageCount - 1)
            {
                Show(tutorialReturn);
                return;
            }

            activeView.ShowPage(++tutorialPage);
        }

        private void Show(Screen next, bool focusComputer = false)
        {
            screen = next;
            matchHud?.SetVisible(IsPlaying);
            backdrop.SetActive(!IsPlaying);
            Button firstButton = activeView.Show(next, focusComputer);
            if (next == Screen.Tutorial)
            {
                activeView.ShowPage(tutorialPage);
            }

            // Set focus after activating the panel so its buttons can be reached from the keyboard.
            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(firstButton != null ? firstButton.gameObject : null);
            }
        }
    }
}
