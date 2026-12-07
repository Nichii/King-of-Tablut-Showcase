using Junnav.KingOfTablut.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Junnav.KingOfTablut
{
    public sealed class TablutMenuView : MonoBehaviour
    {
        [SerializeField] private GameObject startPanel;
        [SerializeField] private GameObject sidePickerPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject tutorialPanel;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject[] tutorialPages;
        [SerializeField] private ScrollRect tutorialScroll;

        [SerializeField] private Button playLocal;
        [SerializeField] private Button playComputer;
        [SerializeField] private Button playBlack;
        [SerializeField] private Button playWhite;
        [SerializeField] private Button sidePickerBack;
        [SerializeField] private Button startTutorial;
        [SerializeField] private Button startExit;
        [SerializeField] private Button resume;
        [SerializeField] private Button restart;
        [SerializeField] private Button pauseTutorial;
        [SerializeField] private Button pauseMainMenu;
        [SerializeField] private Button pauseExit;
        [SerializeField] private Button tutorialBack;
        [SerializeField] private Button tutorialNext;
        [SerializeField] private Button playAgain;
        [SerializeField] private Button resultMainMenu;
        [SerializeField] private TMP_Text tutorialNextLabel;
        [SerializeField] private TMP_Text tutorialProgress;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text resultDetail;

        private readonly Vector3[] corners = new Vector3[4];

        internal int TutorialPageCount => tutorialPages.Length;

        internal void Bind(TablutMatchMenu menu)
        {
            playLocal.onClick.AddListener(() => menu.StartMatch(null));
            playComputer.onClick.AddListener(menu.OpenSidePicker);
            // The buttons describe the player's side, so give the computer the opposite one.
            playBlack.onClick.AddListener(() => menu.StartMatch(TablutPlayer.Defender));
            playWhite.onClick.AddListener(() => menu.StartMatch(TablutPlayer.Attacker));
            sidePickerBack.onClick.AddListener(menu.CloseSidePicker);
            startTutorial.onClick.AddListener(menu.OpenTutorial);
            resume.onClick.AddListener(menu.ResumeMatch);
            restart.onClick.AddListener(menu.RestartMatch);
            pauseTutorial.onClick.AddListener(menu.OpenTutorial);
            pauseMainMenu.onClick.AddListener(menu.ReturnToStart);
            tutorialBack.onClick.AddListener(menu.PreviousPage);
            tutorialNext.onClick.AddListener(menu.NextPage);
            playAgain.onClick.AddListener(menu.RestartMatch);
            resultMainMenu.onClick.AddListener(menu.ReturnToStart);

            // The browser uses its own fullscreen and return controls.
            bool canExit = Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.WindowsEditor;
            BindExit(startExit, menu, canExit);
            BindExit(pauseExit, menu, canExit);
        }

        private static void BindExit(Button button, TablutMatchMenu menu, bool canExit)
        {
            if (button == null)
            {
                return;
            }

            button.gameObject.SetActive(canExit);
            if (canExit)
            {
                button.onClick.AddListener(menu.ExitGame);
            }
        }

        internal Button Show(TablutMatchMenu.Screen screen, bool focusComputer)
        {
            startPanel.SetActive(screen == TablutMatchMenu.Screen.Start);
            sidePickerPanel.SetActive(screen == TablutMatchMenu.Screen.ChooseSide);
            pausePanel.SetActive(screen == TablutMatchMenu.Screen.Pause);
            tutorialPanel.SetActive(screen == TablutMatchMenu.Screen.Tutorial);
            resultPanel.SetActive(screen == TablutMatchMenu.Screen.Result);

            return screen switch
            {
                TablutMatchMenu.Screen.Start => focusComputer ? playComputer : playLocal,
                TablutMatchMenu.Screen.ChooseSide => playBlack,
                TablutMatchMenu.Screen.Pause => resume,
                TablutMatchMenu.Screen.Tutorial => tutorialNext,
                TablutMatchMenu.Screen.Result => playAgain,
                _ => null
            };
        }

        internal Rect GetOpeningBoardViewport(TablutMatchMenu.Screen screen, Rect pixels, bool landscape)
        {
            Rect safe = GetViewportRect((RectTransform)transform, pixels);
            GameObject panel = screen == TablutMatchMenu.Screen.ChooseSide ? sidePickerPanel : startPanel;
            Rect card = GetViewportRect((RectTransform)panel.transform, pixels);

            // The wide layouts place the board beside the card. The portrait card leaves room below it.
            Rect room = landscape
                ? Rect.MinMaxRect(Mathf.Max(safe.xMin, card.xMax), safe.yMin, safe.xMax, safe.yMax)
                : Rect.MinMaxRect(safe.xMin, safe.yMin, safe.xMax, Mathf.Min(safe.yMax, card.yMin));
            return room.width > 0.0f && room.height > 0.0f ? room : safe;
        }

        private Rect GetViewportRect(RectTransform control, Rect pixels)
        {
            control.GetWorldCorners(corners);
            Vector2 lower = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            Vector2 upper = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            return Rect.MinMaxRect(
                Mathf.Clamp01((lower.x - pixels.xMin) / pixels.width),
                Mathf.Clamp01((lower.y - pixels.yMin) / pixels.height),
                Mathf.Clamp01((upper.x - pixels.xMin) / pixels.width),
                Mathf.Clamp01((upper.y - pixels.yMin) / pixels.height));
        }

        internal void ShowPage(int page)
        {
            for (int i = 0; i < tutorialPages.Length; i++)
            {
                tutorialPages[i].SetActive(i == page);
            }

            tutorialProgress.text = $"{page + 1} / {tutorialPages.Length}";
            tutorialNextLabel.text = page == tutorialPages.Length - 1 ? "Done" : "Next";
            if (tutorialScroll != null)
            {
                // Assign the active page as the scroll content so its own layout determines the scroll range.
                tutorialScroll.StopMovement();
                tutorialScroll.content = (RectTransform)tutorialPages[page].transform;
                tutorialScroll.content.anchoredPosition = Vector2.zero;
            }
        }

        internal void SetResult(bool defendersWon)
        {
            resultTitle.text = defendersWon ? "Defenders win" : "Attackers win";
            resultDetail.text = defendersWon ? "The king reached the edge." : "The attackers captured the king.";
        }
    }
}
