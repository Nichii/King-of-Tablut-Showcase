using System.Collections;
using Junnav.KingOfTablut.Gameplay;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Junnav.KingOfTablut.Tests.PlayMode
{
    public class TestTablutGameplayScene
    {
        [UnityTest]
        public IEnumerator KeepsTheOpeningBoardBesideTheDesktopMenu()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            Camera camera = Camera.main;
            ApplyFrame(camera, new Vector2(1280, 720));
            yield return null;
            yield return null;

            RectTransform panel = (RectTransform)GameObject.Find("Start Screen").transform;
            Vector3[] corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            float panelRight = RectTransformUtility.WorldToScreenPoint(null, corners[2]).x;
            SetupPiecePositions positions = Object.FindFirstObjectByType<SetupPiecePositions>();
            Assert.That(panelRight, Is.LessThan(camera.pixelRect.center.x));
            for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
            {
                Vector3 square = positions.GetLocalPosition(new BoardPosition(0, y));
                float squareX = camera.WorldToScreenPoint(positions.transform.TransformPoint(square)).x;
                Assert.That(squareX, Is.GreaterThan(panelRight), $"The menu covers the board at row {y}.");
            }
        }

        [UnityTest]
        public IEnumerator RestoresAllOpeningPiecesOnReturnToTheMainMenu()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");
            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions positions = board.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;
            yield return MovePiece(board, positions, camera, new BoardPosition(0, 3), new BoardPosition(0, 2));

            yield return Navigate("Menu");
            yield return Navigate("Main Menu");
            yield return null;

            TablutGameMode opening = new();
            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition square = new(x, y);
                    int expected = opening.GetPiece(square) == TablutPieceType.Empty ? 0 : 1;
                    Assert.That(GetPiecesAt(positions, square), Has.Length.EqualTo(expected), $"Opening square {square}.");
                }
            }
        }

        [UnityTest]
        public IEnumerator RotationRefreshesTheTitleScreenAndCameraWithoutInput()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            Camera camera = Camera.main;
            var resize = typeof(TablutResponsiveUI).GetMethod("Apply",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector2 landscape = new(1280.0f, 720.0f);
            camera.aspect = landscape.x / landscape.y;
            resize.Invoke(responsive, new object[] { landscape, Screen.height });
            yield return null;
            yield return null;
            Vector3 landscapePosition = camera.transform.position;

            Vector2 portrait = new(320.0f, 568.0f);
            camera.aspect = portrait.x / portrait.y;
            resize.Invoke(responsive, new object[] { portrait, Screen.height });
            yield return null;
            yield return null;

            Assert.IsNotNull(GameObject.Find("Tablut Compact Menus"));
            Assert.IsNotNull(GameObject.Find("Play Local"));
            Assert.AreNotEqual(landscapePosition, camera.transform.position);

            TablutMatchHud hud = Object.FindFirstObjectByType<TablutMatchHud>();
            Assert.IsTrue(hud.GetComponent<Canvas>().enabled, "The hidden HUD must still update its layout for the camera.");
            CanvasGroup visibility = hud.GetComponent<CanvasGroup>();
            Assert.AreEqual(0.0f, visibility.alpha);
            Assert.IsFalse(visibility.blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator KeepsMenusAndHudInsideANotchedPortraitSafeArea()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            const System.Reflection.BindingFlags InstanceMethod = System.Reflection.BindingFlags.Instance
                | System.Reflection.BindingFlags.NonPublic;
            const int renderHeight = 2436;
            Vector2 renderSize = new(1125, renderHeight);

            // A high-density portrait frame should use the touch layout even at a large render resolution.
            typeof(TablutResponsiveUI).GetMethod("Apply", InstanceMethod)
                .Invoke(responsive, new object[] { renderSize, renderHeight });
            Assert.IsNotNull(GameObject.Find("Tablut Compact Menus"));

            typeof(TablutResponsiveUI).GetMethod("ApplyViewport", InstanceMethod).Invoke(responsive,
                new object[] { new Vector2(renderSize.x, 2202.0f), 2202,
                    Rect.MinMaxRect(0.0f, 102.0f / renderHeight, 1.0f, 1.0f - 132.0f / renderHeight) });
            Assert.Greater(responsive.GetComponent<CanvasScaler>().scaleFactor, 3.75f);

            // Simulate the notch inside the actual test window before raycasting against the controls.
            Rect display = responsive.GetComponent<Canvas>().pixelRect;
            Vector2 frameSize = renderSize * Mathf.Min(display.width / renderSize.x, display.height / renderSize.y);
            Rect frame = new(display.center - frameSize * 0.5f, frameSize);
            Rect safePixels = Rect.MinMaxRect(frame.xMin, frame.yMin + frame.height * 102.0f / renderHeight,
                frame.xMax, frame.yMax - frame.height * 132.0f / renderHeight);
            Rect safeViewport = Rect.MinMaxRect((safePixels.xMin - display.xMin) / display.width,
                (safePixels.yMin - display.yMin) / display.height, (safePixels.xMax - display.xMin) / display.width,
                (safePixels.yMax - display.yMin) / display.height);
            Camera.main.pixelRect = frame;
            Camera.main.aspect = renderSize.x / renderSize.y;
            typeof(TablutResponsiveUI).GetMethod("ApplyViewport", InstanceMethod).Invoke(responsive,
                new object[] { new Vector2(375.0f, 734.0f), Mathf.RoundToInt(safePixels.height), safeViewport });
            yield return null;
            Canvas.ForceUpdateCanvases();

            RectTransform compactMenu = GameObject.Find("Tablut Compact Menus").GetComponent<RectTransform>();
            Assert.AreEqual(safeViewport.min, ((RectTransform)compactMenu.parent).anchorMin);
            Assert.AreEqual(safeViewport.max, ((RectTransform)compactMenu.parent).anchorMax);

            RectTransform playLocal = GameObject.Find("Play Local").GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            playLocal.GetWorldCorners(corners);
            Assert.That(corners[0].y, Is.GreaterThanOrEqualTo(safePixels.yMin));
            Assert.That(corners[2].y, Is.LessThanOrEqualTo(safePixels.yMax));

            yield return Navigate("Play Local");
            RectTransform hud = GameObject.Find("Compact HUD").GetComponent<RectTransform>();
            Assert.AreEqual(safeViewport.min, ((RectTransform)hud.parent).anchorMin);
            Assert.AreEqual(safeViewport.max, ((RectTransform)hud.parent).anchorMax);
            Assert.AreEqual(responsive.GetComponent<CanvasScaler>().scaleFactor,
                hud.GetComponentInParent<CanvasScaler>().scaleFactor);

            RectTransform menuButton = GameObject.Find("Menu").GetComponent<RectTransform>();
            menuButton.GetWorldCorners(corners);
            Rect pixels = hud.GetComponentInParent<Canvas>().pixelRect;
            Assert.LessOrEqual(corners[2].y, pixels.yMin + pixels.height * safeViewport.yMax);
        }

        [UnityTest]
        public IEnumerator ShortLandscapeKeepsTheHudReadableAtDifferentPixelDensities()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            var resize = typeof(TablutResponsiveUI).GetMethod("Apply",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector2 viewport = new(844, 346);
            const float minimumMenuHeight = 36.0f;
            const float minimumFeedbackSize = 12.0f;
            foreach (int density in new[] { 1, 2 })
            {
                // The WebGL footer leaves 346 CSS pixels for the game on an 844 × 390 screen.
                resize.Invoke(responsive, new object[] { viewport, (int)viewport.y * density });
                yield return null;
                Canvas.ForceUpdateCanvases();

                GameObject hud = GameObject.Find("Desktop HUD");
                Assert.IsNotNull(hud);
                RectTransform button = hud.GetComponentInChildren<Button>().GetComponent<RectTransform>();
                Vector3[] corners = new Vector3[4];
                button.GetWorldCorners(corners);
                float menuHeight = (corners[2].y - corners[0].y) / density;
                Assert.That(menuHeight, Is.GreaterThanOrEqualTo(minimumMenuHeight), $"Menu height at {density}x.");

                TMP_Text feedback = GameObject.Find("Select a piece to see its moves.").GetComponent<TMP_Text>();
                float feedbackSize = feedback.fontSize * feedback.canvas.scaleFactor / density;
                Assert.That(feedbackSize, Is.GreaterThanOrEqualTo(minimumFeedbackSize), $"Feedback size at {density}x.");
            }
        }

        [UnityTest]
        public IEnumerator KeepsTheBoardPlayableWhenTheViewportRotates()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;
            camera.aspect = 16.0f / 9.0f;
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return null;
            Vector3 landscapePosition = camera.transform.position;
            Quaternion landscapeRotation = camera.transform.rotation;

            camera.aspect = 320.0f / 568.0f;
            yield return null;

            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition square = new(x, y);
                    Vector3 world = piecePositions.transform.TransformPoint(piecePositions.GetLocalPosition(square));
                    Vector3 viewport = camera.WorldToViewportPoint(world);
                    Assert.Greater(viewport.z, camera.nearClipPlane, $"Square {square} is behind the camera.");
                    Assert.That(viewport.x, Is.InRange(0.01f, 0.99f), $"Square {square} is clipped horizontally.");
                    Assert.That(viewport.y, Is.InRange(0.01f, 0.99f), $"Square {square} is clipped vertically.");
                }
            }

            BoardPosition right = new(8, 3);
            BoardPosition left = new(0, 3);
            ClickSquare(boardView, piecePositions, camera, right);
            AssertFeedback("Attackers to move", "Select a marked square.");
            ClickSquare(boardView, piecePositions, camera, right);
            ClickSquare(boardView, piecePositions, camera, left);
            AssertFeedback("Attackers to move", "Select a marked square.");

            camera.aspect = 16.0f / 9.0f;
            Canvas.ForceUpdateCanvases();
            yield return null;
            yield return null;
            Assert.That(Vector3.Distance(landscapePosition, camera.transform.position), Is.LessThan(0.0001f));
            Assert.AreEqual(landscapeRotation, camera.transform.rotation);
            AssertFeedback("Attackers to move", "Select a marked square.");

            BoardPosition destination = new(0, 2);
            ClickSquare(boardView, piecePositions, camera, destination);
            yield return WaitForBoard(() => GetPiecesAt(piecePositions, destination).Length == 1);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, left).Length);
        }

        [UnityTest]
        public IEnumerator FitsTheWholeBoardAroundTheCenterAcrossAspectRatios()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            Camera camera = Camera.main;
            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions positions = board.GetComponent<SetupPiecePositions>();
            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            var resize = typeof(TablutResponsiveUI).GetMethod("Apply",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Vector2[] sizes = { new(1280, 720), new(844, 390), new(320, 568), new(2048, 640) };
            var hits = new System.Collections.Generic.List<RaycastResult>();
            PointerEventData pointer = new(EventSystem.current);
            foreach (Vector2 size in sizes)
            {
                camera.aspect = size.x / size.y;
                resize.Invoke(responsive, new object[] { size, Screen.height });
                Canvas.ForceUpdateCanvases();
                yield return null;
                yield return null;

                Vector3 center = camera.WorldToViewportPoint(positions.transform.position);
                Assert.That(center.x, Is.EqualTo(0.5f).Within(0.025f), $"Horizontal center at {size}.");
                Assert.That(center.y, Is.EqualTo(0.5f).Within(0.025f), $"Vertical center at {size}.");
                for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
                {
                    for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                    {
                        BoardPosition square = new(x, y);
                        Vector3 world = positions.transform.TransformPoint(positions.GetLocalPosition(square));
                        Vector3 point = camera.WorldToViewportPoint(world);
                        Assert.That(point.x, Is.InRange(0.01f, 0.99f), $"Square {square} at {size}.");
                        Assert.That(point.y, Is.InRange(0.01f, 0.99f), $"Square {square} at {size}.");
                        pointer.position = camera.WorldToScreenPoint(world);
                        EventSystem.current.RaycastAll(pointer, hits);
                        Assert.IsNotEmpty(hits, $"Square {square} at {size}.");
                        Assert.AreSame(board.gameObject, hits[0].gameObject, $"Square {square} at {size}.");
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator ShortPortraitUsesTheWidthAvailableBetweenHudPanels()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            Camera camera = Camera.main;
            ApplyFrame(camera, new Vector2(390, 622));
            yield return null;
            yield return null;

            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            Bounds surface = board.GetComponent<BoxCollider>().bounds;
            Vector3 left = camera.WorldToViewportPoint(new Vector3(surface.min.x, surface.max.y, surface.min.z));
            Vector3 right = camera.WorldToViewportPoint(new Vector3(surface.max.x, surface.max.y, surface.min.z));
            Assert.That(right.x - left.x, Is.GreaterThanOrEqualTo(0.75f));
            Assert.That(left.x, Is.GreaterThanOrEqualTo(0.01f));
            Assert.That(right.x, Is.LessThanOrEqualTo(0.99f));

            SetupPiecePositions positions = board.GetComponent<SetupPiecePositions>();
            ClickSquare(board, positions, camera, new BoardPosition(0, 3));
            AssertFeedback("Attackers to move", "Select a marked square.");
            ClickSquare(board, positions, camera, new BoardPosition(8, 3));
            AssertFeedback("Attackers to move", "Select a marked square.");
        }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        [UnityTest]
        public IEnumerator WindowsExitButtonFitsInsideBothMenusAtBothSizes()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            Vector2[] sizes = { new(1280, 720), new(390, 622) };
            foreach (Vector2 size in sizes)
            {
                ApplyFrame(Camera.main, size);
                yield return null;
                yield return null;
                Assert.AreEqual(size.x < size.y, GameObject.Find("Tablut Compact Menus") != null);
                AssertExitButtonFits("Start Screen");
                yield return Navigate("Play Local");
                yield return Navigate("Menu");
                yield return null;
                AssertExitButtonFits("Match Menu");
                yield return Navigate("Main Menu");
            }
        }

        private static void AssertExitButtonFits(string panelName)
        {
            Canvas.ForceUpdateCanvases();
            GameObject panel = GameObject.Find(panelName);
            GameObject exit = GameObject.Find("Exit Game");
            Assert.IsNotNull(exit);
            RectTransform button = exit.GetComponent<RectTransform>();
            RectTransform menu = panel.GetComponent<RectTransform>();
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(menu, button);
            Assert.That(button.rect.width, Is.GreaterThan(0.0f));
            Assert.That(button.rect.height, Is.GreaterThan(0.0f));
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(menu.rect.xMin));
            Assert.That(bounds.max.x, Is.LessThanOrEqualTo(menu.rect.xMax));
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(menu.rect.yMin));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(menu.rect.yMax));
            Assert.IsTrue(exit.GetComponent<Button>().IsInteractable());

            EventSystem events = EventSystem.current;
            PointerEventData pointer = new(events) { position = RectTransformUtility.WorldToScreenPoint(null, button.position) };
            System.Collections.Generic.List<RaycastResult> hits = new();
            events.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits);
            Assert.AreSame(exit, hits[0].gameObject, $"Exit Game on {panelName} at {pointer.position}.");
        }
#endif

        private static void ApplyFrame(Camera camera, Vector2 size)
        {
            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            Rect display = responsive.GetComponent<Canvas>().pixelRect;
            Vector2 frame = size * Mathf.Min(display.width / size.x, display.height / size.y);
            Vector2 fraction = new(frame.x / display.width, frame.y / display.height);
            camera.pixelRect = new Rect(display.center - frame * 0.5f, frame);
            camera.aspect = size.x / size.y;
            Rect safeViewport = new((Vector2.one - fraction) * 0.5f, fraction);
            typeof(TablutResponsiveUI).GetMethod("ApplyViewport",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(responsive, new object[] { size, Mathf.RoundToInt(frame.y), safeViewport });
        }

        [UnityTest]
        public IEnumerator LandscapeKeepsTheAuthoredBoardScaleAndBothOrientationsKeepTheTilt()
        {
            Vector3 authoredPosition = default;
            Quaternion authoredRotation = default;
            float authoredFieldOfView = 0.0f;
            void RecordAuthoredCamera(Scene scene, LoadSceneMode mode)
            {
                Camera camera = Camera.main;
                authoredPosition = camera.transform.position;
                authoredRotation = camera.transform.rotation;
                authoredFieldOfView = camera.fieldOfView;
            }

            SceneManager.sceneLoaded += RecordAuthoredCamera;
            try
            {
                yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            }
            finally
            {
                SceneManager.sceneLoaded -= RecordAuthoredCamera;
            }
            yield return Navigate("Play Local");

            Camera playingCamera = Camera.main;
            Bounds surface = Object.FindFirstObjectByType<TablutBoardView>().GetComponent<BoxCollider>().bounds;
            float authoredHeight = GetProjectedBoardHeight(surface, authoredPosition, authoredRotation, authoredFieldOfView);
            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            var resize = typeof(TablutResponsiveUI).GetMethod("ApplyViewport",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Rect display = playingCamera.pixelRect;
            Vector2[] sizes = { new(844, 346), new(844, 390), new(1280, 720), new(320, 568) };
            foreach (Vector2 size in sizes)
            {
                // Give the camera and HUD the same aspect ratio inside the test runner's Game view.
                Vector2 frame = size * Mathf.Min(display.width / size.x, display.height / size.y);
                Vector2 fraction = new(frame.x / display.width, frame.y / display.height);
                Rect safeViewport = new((Vector2.one - fraction) * 0.5f, fraction);
                playingCamera.pixelRect = new Rect(display.center - frame * 0.5f, frame);
                playingCamera.aspect = size.x / size.y;
                resize.Invoke(responsive, new object[] { size, Mathf.RoundToInt(frame.y), safeViewport });
                Canvas.ForceUpdateCanvases();
                yield return null;
                yield return null;

                Assert.That(Quaternion.Angle(authoredRotation, playingCamera.transform.rotation), Is.LessThan(0.01f));
                if (size.x > size.y)
                {
                    float height = GetProjectedBoardHeight(surface, playingCamera.transform.position,
                        playingCamera.transform.rotation, playingCamera.fieldOfView);
                    Assert.That(height / authoredHeight, Is.InRange(0.96f, 1.04f), $"Board scale at {size}.");
                }
            }
        }

        private static float GetProjectedBoardHeight(Bounds surface, Vector3 position, Quaternion rotation, float fieldOfView)
        {
            Quaternion inverse = Quaternion.Inverse(rotation);
            float slope = Mathf.Tan(fieldOfView * Mathf.Deg2Rad * 0.5f);
            Vector3 near = new(surface.center.x, surface.max.y, surface.min.z);
            Vector3 far = new(surface.center.x, surface.max.y, surface.max.z);
            near = inverse * (near - position);
            far = inverse * (far - position);
            return Mathf.Abs(far.y / far.z - near.y / near.z) / (2.0f * slope);
        }

        [UnityTest]
        public IEnumerator WheelZoomsAndLeftDragPansWithoutSelectingASquare()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            Camera camera = Camera.main;
            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            Vector2 center = camera.WorldToScreenPoint(board.transform.position);
            float fittedFieldOfView = camera.fieldOfView;
            int clicks = 0;
            board.SquareClicked += _ => clicks++;
            System.Action restoreInputSettings = AllowInputWithoutGameViewFocus();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center, scroll = new Vector2(0, 120) });
                yield return null;
                yield return null;
                Assert.Less(camera.fieldOfView, fittedFieldOfView);

                Vector3 beforeDrag = camera.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = center, buttons = 1 });
                yield return null;
                Vector2 dragEnd = center + Vector2.right * 35;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = dragEnd, buttons = 1 });
                yield return null;
                yield return null;
                Assert.AreNotEqual(beforeDrag, camera.transform.position);

                InputSystem.QueueStateEvent(mouse, new MouseState { position = dragEnd });
                yield return null;
                Assert.AreEqual(0, clicks);

                InputSystem.QueueStateEvent(mouse, new MouseState { position = dragEnd, scroll = new Vector2(0, -1200) });
                yield return null;
                yield return null;
                Assert.That(camera.fieldOfView, Is.EqualTo(fittedFieldOfView).Within(0.01f));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                restoreInputSettings();
            }
        }

        [UnityTest]
        public IEnumerator PinchZoomsAndMovesTheBoardWithoutTurningEitherFingerIntoATap()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            Camera camera = Camera.main;
            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            Vector2 center = camera.WorldToScreenPoint(board.transform.position);
            float fittedFieldOfView = camera.fieldOfView;
            int clicks = 0;
            board.SquareClicked += _ => clicks++;
            System.Action restoreInputSettings = AllowInputWithoutGameViewFocus();
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                QueueTouch(screen, 1, center - Vector2.right * 25, UnityEngine.InputSystem.TouchPhase.Began);
                QueueTouch(screen, 2, center + Vector2.right * 25, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                QueueTouch(screen, 1, center - Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Moved);
                QueueTouch(screen, 2, center + Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                yield return null;
                Assert.Less(camera.fieldOfView, fittedFieldOfView);

                Vector3 beforePan = camera.transform.position;
                Vector2 movedCenter = center + Vector2.right * 30;
                QueueTouch(screen, 1, movedCenter - Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Moved);
                QueueTouch(screen, 2, movedCenter + Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Moved);
                yield return null;
                yield return null;
                Assert.AreNotEqual(beforePan, camera.transform.position);
                QueueTouch(screen, 1, movedCenter - Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Ended);
                QueueTouch(screen, 2, movedCenter + Vector2.right * 55, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreEqual(0, clicks);

                Vector2 tap = camera.WorldToScreenPoint(board.transform.position);
                QueueTouch(screen, 3, tap - Vector2.right * 12, UnityEngine.InputSystem.TouchPhase.Began);
                QueueTouch(screen, 4, tap + Vector2.right * 12, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                QueueTouch(screen, 3, tap - Vector2.right * 12, UnityEngine.InputSystem.TouchPhase.Ended);
                QueueTouch(screen, 4, tap + Vector2.right * 12, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreEqual(0, clicks, "Two fingers should never become taps, even if neither crossed the drag threshold.");

                QueueTouch(screen, 5, tap, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                QueueTouch(screen, 5, tap, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                Assert.AreEqual(1, clicks, "A separate tap after a pinch should still select a square.");
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                restoreInputSettings();
            }
        }

        private static void QueueTouch(Touchscreen screen, int id, Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, position = position, phase = phase });
        }

        [UnityTest]
        public IEnumerator CanPanToAndClickBothCornersAtMaximumZoom()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            Camera camera = Camera.main;
            TablutBoardView board = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions positions = board.GetComponent<SetupPiecePositions>();
            PointerEventData pointer = new(EventSystem.current)
            {
                position = camera.WorldToScreenPoint(board.transform.position),
                scrollDelta = Vector2.up * 120.0f,
                button = PointerEventData.InputButton.Left
            };
            Assert.IsTrue(ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.scrollHandler));
            yield return null;
            yield return null;

            BoardPosition? clicked = null;
            board.SquareClicked += square => clicked = square;
            pointer.delta = camera.pixelRect.size * 2.0f;
            Assert.IsTrue(ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.dragHandler));
            yield return null;
            yield return null;
            BoardPosition firstCorner = new(0, 0);
            ClickSquare(board, positions, camera, firstCorner);
            Assert.AreEqual(firstCorner, clicked);

            pointer.delta = -pointer.delta;
            Assert.IsTrue(ExecuteEvents.Execute(board.gameObject, pointer, ExecuteEvents.dragHandler));
            yield return null;
            yield return null;
            BoardPosition lastCorner = new(TablutBoard.TotalHorizontalSquares - 1, TablutBoard.TotalVerticalSquares - 1);
            ClickSquare(board, positions, camera, lastCorner);
            Assert.AreEqual(lastCorner, clicked);
        }

        [UnityTest]
        public IEnumerator MapsExactHalfSquareBoundariesToTheNextSquare()
        {
            GameObject board = new("Test Board");
            try
            {
                SetupPiecePositions positions = board.AddComponent<SetupPiecePositions>();
                const float boundary = -3.5f * 0.175f;
                const float adjacentPoint = 0.00001f;

                Assert.AreEqual(new BoardPosition(1, 1), positions.GetBoardPosition(new Vector3(boundary, 0.0f, boundary)));
                Assert.AreEqual(new BoardPosition(0, 0),
                    positions.GetBoardPosition(new Vector3(boundary - adjacentPoint, 0.0f, boundary - adjacentPoint)));
                Assert.AreEqual(new BoardPosition(1, 1),
                    positions.GetBoardPosition(new Vector3(boundary + adjacentPoint, 0.0f, boundary + adjacentPoint)));
            }
            finally
            {
                Object.Destroy(board);
            }
            yield return null;
        }

        [UnityTest]
        public IEnumerator CanPlayAnOpeningMove()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;
            Assert.IsNotNull(camera);

            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 2);
            Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);

            ClickSquare(boardView, piecePositions, camera, from);
            ClickSquare(boardView, piecePositions, camera, new BoardPosition(1, 2));
            AssertFeedback("Attackers to move", "Move along a row or column.");
            Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);

            GameObject movingPawn = GetPiecesAt(piecePositions, from)[0];
            Vector3 origin = movingPawn.transform.localPosition;
            Vector3 destination = piecePositions.GetLocalPosition(to);
            ClickSquare(boardView, piecePositions, camera, to);

            AssertFeedback("Attackers to move", "Move in progress.");
            Assert.AreEqual(origin, movingPawn.transform.localPosition);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);
            yield return WaitForBoard(() => movingPawn.transform.localPosition != origin);
            float traveled = Vector3.Distance(movingPawn.transform.localPosition, origin);
            Assert.Greater(traveled, 0.0f);
            Assert.Less(traveled, Vector3.Distance(origin, destination));

            ClickSquare(boardView, piecePositions, camera, new BoardPosition(4, 2));
            yield return WaitForBoard(() => GameObject.Find("Attackers to move").GetComponent<TMP_Text>().text
                == "Defenders to move");
            Assert.IsFalse(System.Array.Exists(piecePositions.GetComponentsInChildren<LineRenderer>(),
                marker => marker.gameObject.activeInHierarchy));

            Assert.AreEqual(0, GetPiecesAt(piecePositions, from).Length);
            Assert.AreSame(movingPawn, GetPiecesAt(piecePositions, to)[0]);
            AssertFeedback("Defenders to move", "Select a piece to see its moves.");

            yield return RestartMatch();
            yield return null;

            Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);
            AssertFeedback("Attackers to move", "Select a piece to see its moves.");
        }

        [UnityTest]
        public IEnumerator RestartRestoresAnAnimatingPiece()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 0);
            GameObject pawn = GetPiecesAt(piecePositions, from)[0];
            Vector3 origin = pawn.transform.localPosition;
            ClickSquare(boardView, piecePositions, Camera.main, from);
            ClickSquare(boardView, piecePositions, Camera.main, to);
            yield return WaitForBoard(() => pawn.transform.localPosition != origin);

            Object.FindFirstObjectByType<TablutMatchController>().RestartMatch();
            yield return new WaitForSecondsRealtime(0.55f);

            Assert.AreSame(pawn, GetPiecesAt(piecePositions, from)[0]);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);
            AssertFeedback("Attackers to move", "Select a piece to see its moves.");
        }

        [UnityTest]
        public IEnumerator ShowsMultipleCapturesAndAnAttackerWin()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;

            // Set up captures in two directions from (3, 3).
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(0, 5), new BoardPosition(3, 5));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 6), new BoardPosition(5, 6));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(8, 3), new BoardPosition(5, 3));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(5, 6), new BoardPosition(4, 6));
            BoardPosition firstCapture = new(3, 4);
            BoardPosition secondCapture = new(4, 3);
            GameObject firstPawn = GetPiecesAt(piecePositions, firstCapture)[0];
            GameObject secondPawn = GetPiecesAt(piecePositions, secondCapture)[0];
            Vector3 firstScale = firstPawn.transform.localScale;
            Vector3 secondScale = secondPawn.transform.localScale;
            ClickSquare(boardView, piecePositions, camera, new BoardPosition(3, 0));
            ClickSquare(boardView, piecePositions, camera, new BoardPosition(3, 3));

            Assert.IsTrue(firstPawn.activeSelf);
            Assert.IsTrue(secondPawn.activeSelf);
            yield return WaitForBoard(() => firstPawn != null && firstPawn.transform.localScale != firstScale);
            Assert.IsTrue(firstPawn.activeSelf);
            Assert.IsTrue(secondPawn.activeSelf);
            Assert.Less(firstPawn.transform.localScale.sqrMagnitude, firstScale.sqrMagnitude);
            Assert.Less(secondPawn.transform.localScale.sqrMagnitude, secondScale.sqrMagnitude);
            yield return WaitForBoard(() => firstPawn == null && secondPawn == null);

            Assert.AreEqual(0, GetPiecesAt(piecePositions, firstCapture).Length);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, secondCapture).Length);
            AssertFeedback("Defenders to move", "2 defenders were captured.");

            // Clear the remaining squares next to the throne and surround the king.
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(5, 4), new BoardPosition(5, 6));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(5, 3), new BoardPosition(5, 4));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 5), new BoardPosition(6, 5));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(3, 5), new BoardPosition(4, 5));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(6, 5), new BoardPosition(6, 6));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(3, 3), new BoardPosition(3, 4));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 2), new BoardPosition(5, 2));
            GameObject king = GetPiecesAt(piecePositions, TablutBoard.CastleSquare)[0];
            Vector3 kingScale = king.transform.localScale;
            ClickSquare(boardView, piecePositions, camera, new BoardPosition(4, 1));
            ClickSquare(boardView, piecePositions, camera, new BoardPosition(4, 3));

            yield return WaitForBoard(() => king.transform.localScale != kingScale);
            Assert.IsNull(GameObject.Find("Result Title"));
            yield return WaitForBoard(() => GameObject.Find("Result Title") != null);

            AssertFeedback("Attackers win", "The attackers captured the king.");
            Assert.AreSame(king, GetPiecesAt(piecePositions, TablutBoard.CastleSquare)[0]);
            Assert.AreEqual(kingScale, king.transform.localScale);
            Assert.AreEqual("Attackers win", GameObject.Find("Result Title").GetComponent<TMP_Text>().text);
            yield return Navigate("Main Menu");
            Assert.IsNotNull(GameObject.Find("Play Local"));
        }

        [UnityTest]
        public IEnumerator ShowsASingleCaptureAndADefenderWin()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;

            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(0, 3), new BoardPosition(0, 2));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 3), new BoardPosition(6, 3));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(3, 0), new BoardPosition(3, 3));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 2), new BoardPosition(3, 2));

            AssertFeedback("Attackers to move", "An attacker was captured.");

            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(8, 3), new BoardPosition(8, 2));
            yield return MovePiece(boardView, piecePositions, camera, TablutBoard.CastleSquare, new BoardPosition(4, 2));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(8, 2), new BoardPosition(8, 3));
            yield return MovePiece(boardView, piecePositions, camera, new BoardPosition(4, 2), new BoardPosition(8, 2));

            AssertFeedback("Defenders win", "The king reached the edge.");
            Assert.AreEqual("Defenders win", GameObject.Find("Result Title").GetComponent<TMP_Text>().text);
            yield return Navigate("Play Again");
            AssertFeedback("Attackers to move", "Select a piece to see its moves.");
            Assert.AreEqual(1, GetPiecesAt(piecePositions, TablutBoard.CastleSquare).Length);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator BoardHitAreaFollowsTheConfiguredSquareSpacing()
        {
            GameObject board = new("Test Board");
            board.SetActive(false);
            try
            {
                board.transform.SetPositionAndRotation(new Vector3(3.0f, 1.0f, -2.0f), Quaternion.Euler(0.0f, 30.0f, 0.0f));
                SetupPiecePositions positions = board.AddComponent<SetupPiecePositions>();
                BoxCollider surface = board.AddComponent<BoxCollider>();
                TablutBoardView view = board.AddComponent<TablutBoardView>();

                const float spacing = 0.25f;
                const float thickness = 0.05f;
                Vector3 surfaceCenter = new(0.0f, -thickness * 0.5f, 0.0f);
                surface.size = new Vector3(1.0f, thickness, 1.0f);
                surface.center = surfaceCenter;
                SerializedObject positionSettings = new(positions);
                positionSettings.FindProperty("positionSpacing").floatValue = spacing;
                positionSettings.ApplyModifiedPropertiesWithoutUndo();
                SerializedObject viewSettings = new(view);
                viewSettings.FindProperty("piecePositions").objectReferenceValue = positions;
                viewSettings.ApplyModifiedPropertiesWithoutUndo();

                board.SetActive(true);
                yield return null;
                Physics.SyncTransforms();

                Assert.AreEqual(TablutBoard.TotalHorizontalSquares * spacing, surface.size.x);
                Assert.AreEqual(TablutBoard.TotalVerticalSquares * spacing, surface.size.z);
                Assert.AreEqual(thickness, surface.size.y);
                Assert.AreEqual(surfaceCenter, surface.center);

                BoardPosition lastSquare = new(TablutBoard.TotalHorizontalSquares - 1, TablutBoard.TotalVerticalSquares - 1);
                Vector3 nearCorner = positions.GetLocalPosition(lastSquare) + new Vector3(spacing * 0.45f, 0.0f, spacing * 0.45f);
                Ray ray = new(board.transform.TransformPoint(nearCorner) + Vector3.up, Vector3.down);
                Assert.IsTrue(surface.Raycast(ray, out RaycastHit hit, 2.0f));
                Assert.AreEqual(lastSquare, positions.GetBoardPosition(hit.point));

                Vector3 pastEdge = nearCorner + Vector3.right * (spacing * 0.1f);
                ray = new Ray(board.transform.TransformPoint(pastEdge) + Vector3.up, Vector3.down);
                Assert.IsFalse(surface.Raycast(ray, out _, 2.0f));
            }
            finally
            {
                Object.Destroy(board);
            }
        }

        [UnityTest]
        public IEnumerator BoardMarkersUseTheirInspectorStyleWhenReused()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            BoardPosition selectedSquare = new(0, 3);
            BoardPosition destination = new(0, 2);
            boardView.ShowSelection(selectedSquare, new[] { destination });

            LineRenderer[] markers = piecePositions.GetComponentsInChildren<LineRenderer>();
            Assert.AreEqual(2, markers.Length);
            Vector3 selectedCenter = piecePositions.GetLocalPosition(selectedSquare);
            Vector3 destinationCenter = piecePositions.GetLocalPosition(destination);
            AssertBoardMarker(markers[0], selectedCenter + new Vector3(0.082f, 0.02f, 0.0f),
                new Color(1.0f, 0.78f, 0.32f), 0.012f, 20);
            AssertBoardMarker(markers[1], destinationCenter + new Vector3(0.035f, 0.02f, 0.0f),
                new Color(0.38f, 0.87f, 0.77f), 0.012f, 20);

            SerializedObject board = new(boardView);
            SerializedProperty width = board.FindProperty("markerWidth");
            Assert.IsNotNull(width, "The marker width must be editable on the board view.");
            width.floatValue = 0.015f;
            board.FindProperty("markerSegments").intValue = 12;
            board.FindProperty("markerHeight").floatValue = 0.04f;
            board.FindProperty("selectionMarkerRadius").floatValue = 0.07f;
            board.FindProperty("selectionMarkerColor").colorValue = Color.yellow;
            board.FindProperty("destinationMarkerRadius").floatValue = 0.025f;
            board.FindProperty("destinationMarkerColor").colorValue = Color.cyan;
            board.ApplyModifiedPropertiesWithoutUndo();

            // The cached renderers should pick up the updated appearance when drawn again.
            boardView.ShowSelection(selectedSquare, new[] { destination });
            CollectionAssert.AreEqual(markers, piecePositions.GetComponentsInChildren<LineRenderer>());
            AssertBoardMarker(markers[0], selectedCenter + new Vector3(0.07f, 0.04f, 0.0f),
                Color.yellow, 0.015f, 12);
            AssertBoardMarker(markers[1], destinationCenter + new Vector3(0.025f, 0.04f, 0.0f),
                Color.cyan, 0.015f, 12);

            boardView.ShowSelection(selectedSquare, System.Array.Empty<BoardPosition>());
            Assert.IsTrue(markers[0].gameObject.activeSelf);
            Assert.IsFalse(markers[1].gameObject.activeSelf);
            boardView.ClearSelection();
            Assert.IsFalse(markers[0].gameObject.activeSelf);
        }

        private static void AssertBoardMarker(LineRenderer marker, Vector3 firstPoint, Color color, float width, int segments)
        {
            Assert.AreEqual(segments, marker.positionCount);
            Assert.AreEqual(width, marker.widthMultiplier);
            Assert.AreEqual((Color32)color, (Color32)marker.startColor);
            Assert.AreEqual((Color32)color, (Color32)marker.endColor);
            Assert.Less(Vector3.Distance(firstPoint, marker.GetPosition(0)), 0.0001f);
        }

        [UnityTest]
        public IEnumerator BoardAnimationSettingsKeepTheExistingDefaultsAndCanSkipTheSlide()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            SerializedObject board = new(boardView);
            SerializedProperty moveLimit = board.FindProperty("maximumMoveDuration");
            Assert.IsNotNull(moveLimit, "The maximum move duration must be editable on the board view.");
            Assert.AreEqual(0.36f, moveLimit.floatValue);
            Assert.AreEqual(0.16f, board.FindProperty("baseMoveDuration").floatValue);
            Assert.AreEqual(0.04f, board.FindProperty("moveDurationPerSquare").floatValue);
            Assert.AreEqual(0.22f, board.FindProperty("captureDuration").floatValue);
            Assert.AreEqual(0.08f, board.FindProperty("capturedPawnRise").floatValue);
            Assert.AreEqual(0.3f, board.FindProperty("capturedKingShrink").floatValue);

            moveLimit.floatValue = 0.0f;
            board.ApplyModifiedPropertiesWithoutUndo();

            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 2);
            GameObject pawn = GetPiecesAt(piecePositions, from)[0];
            Vector3 origin = pawn.transform.localPosition;
            Vector3 destination = piecePositions.GetLocalPosition(to);
            ClickSquare(boardView, piecePositions, Camera.main, from);
            ClickSquare(boardView, piecePositions, Camera.main, to);

            // A zero duration should snap to the destination without drawing an intermediate position.
            yield return WaitForBoard(() =>
            {
                Vector3 position = pawn.transform.localPosition;
                Assert.IsTrue(position == origin || position == destination);
                return position == destination;
            });
            Assert.AreSame(pawn, GetPiecesAt(piecePositions, to)[0]);
        }

        [UnityTest]
        public IEnumerator ChoosingWhiteLetsTheComputerOpenAfterEachRestart()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            yield return Navigate("Play vs Computer");
            Assert.AreEqual("Play as Black", EventSystem.current.currentSelectedGameObject.name);
            Assert.IsNotNull(GameObject.Find("Play as Black"));
            Assert.IsNotNull(GameObject.Find("Play as White"));
            yield return Navigate("Back");
            Assert.AreEqual("Play vs Computer", EventSystem.current.currentSelectedGameObject.name);
            yield return Navigate("Play vs Computer");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            TablutGameMode opening = new();

            yield return Navigate("Play as White");
            for (int i = 0; i < 2; i++)
            {
                yield return WaitForBoard(() => GameObject.Find("Attackers to move").GetComponent<TMP_Text>().text
                    == "Defenders to move");
                AssertLegalComputerMove(opening, piecePositions);
                ClickSquare(boardView, piecePositions, Camera.main, TablutBoard.CastleSquare);
                AssertFeedback("Defenders to move", "This piece has no legal moves.");

                if (i == 0)
                {
                    yield return RestartMatch();
                }
            }
        }

        [UnityTest]
        public IEnumerator ComputerDefenderRepliesAfterRestartAndResume()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            yield return Navigate("Play vs Computer");
            yield return Navigate("Play as Black");
            AssertFeedback("Attackers to move", "Select a piece to see its moves.");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;
            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 2);
            TablutGameMode expected = new();
            Assert.IsTrue(expected.MovePiece(from, to));
            TMP_Text turn = GameObject.Find("Attackers to move").GetComponent<TMP_Text>();

            for (int i = 0; i < 2; i++)
            {
                yield return RestartMatch();
                ClickSquare(boardView, piecePositions, camera, from);
                ClickSquare(boardView, piecePositions, camera, to);
                if (i == 0)
                {
                    Object.FindFirstObjectByType<TablutMatchMenu>().OpenPause();
                }

                // The HUD still shows the attackers while their piece is moving.
                yield return WaitForBoard(() => turn.text == "Defenders to move");
                if (i == 0)
                {
                    AssertBoardOccupancy(expected, piecePositions);
                    yield return Navigate("Resume");
                }

                yield return WaitForBoard(() => turn.text == "Attackers to move");

                AssertLegalComputerMove(expected, piecePositions);
            }
        }

        private static void AssertLegalComputerMove(TablutGameMode before, SetupPiecePositions positions)
        {
            var origins = new System.Collections.Generic.List<BoardPosition>();
            var destinations = new System.Collections.Generic.List<BoardPosition>();
            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition square = new(x, y);
                    bool occupied = GetPiecesAt(positions, square).Length > 0;
                    if (!occupied && before.CanSelectPiece(square))
                    {
                        origins.Add(square);
                    }
                    if (occupied && before.GetPiece(square) == TablutPieceType.Empty)
                    {
                        destinations.Add(square);
                    }
                }
            }

            Assert.That(origins, Has.Count.EqualTo(1));
            Assert.That(destinations, Has.Count.EqualTo(1));
            CollectionAssert.Contains(before.GetLegalDestinations(origins[0]), destinations[0]);
        }

        private static void AssertBoardOccupancy(TablutGameMode match, SetupPiecePositions positions)
        {
            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition square = new(x, y);
                    int expected = match.GetPiece(square) == TablutPieceType.Empty ? 0 : 1;
                    Assert.That(GetPiecesAt(positions, square), Has.Length.EqualTo(expected), $"Square {square}.");
                }
            }
        }

        [UnityTest]
        public IEnumerator PlayAgainKeepsThePlayersSideInAComputerMatch()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            TablutScenario scenario = AssetDatabase.LoadAssetAtPath<TablutScenario>(
                "Assets/Junnav/King Of Tablut/Level/Scenarios/King Escape.asset");
            Assert.IsNotNull(scenario);
            AssignScenario(scenario);
            yield return Navigate("Play vs Computer");
            yield return Navigate("Play as White");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            BoardPosition from = new(4, 2);
            BoardPosition edge = new(4, 0);
            yield return MovePiece(boardView, piecePositions, Camera.main, from, edge);
            Assert.AreEqual("Defenders win", GameObject.Find("Result Title").GetComponent<TMP_Text>().text);

            yield return Navigate("Play Again");
            AssertFeedback("Defenders to move", "Select a piece to see its moves.");
            yield return MovePiece(boardView, piecePositions, Camera.main, from, edge);
            Assert.AreEqual("Defenders win", GameObject.Find("Result Title").GetComponent<TMP_Text>().text);
        }

        [UnityTest]
        public IEnumerator RestartsTheAssignedScenarioWithoutChangingTheAsset()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            yield return Navigate("Play Local");

            TablutScenario scenario = AssetDatabase.LoadAssetAtPath<TablutScenario>(
                "Assets/Junnav/King Of Tablut/Level/Scenarios/King Escape.asset");
            Assert.IsNotNull(scenario);
            string assetBeforeMatch = EditorJsonUtility.ToJson(scenario);
            Assert.AreEqual("King Escape", scenario.ScenarioName);
            Assert.IsNotEmpty(scenario.Description);

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            Camera camera = Camera.main;
            BoardPosition from = new(4, 2);
            BoardPosition edge = new(4, 0);

            AssignScenario(scenario);
            for (int i = 0; i < 2; i++)
            {
                yield return RestartMatch();
                AssertFeedback("Defenders to move", "Select a piece to see its moves.");
                Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length);
                Assert.AreEqual(0, GetPiecesAt(piecePositions, edge).Length);

                yield return MovePiece(boardView, piecePositions, camera, from, edge);
                AssertFeedback("Defenders win", "The king reached the edge.");
                Assert.AreEqual(1, GetPiecesAt(piecePositions, edge).Length);
            }

            Assert.AreEqual(assetBeforeMatch, EditorJsonUtility.ToJson(scenario));
        }

        [UnityTest]
        public IEnumerator InvalidScenarioRestartsTheStandardMatch()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 2);
            yield return MovePiece(boardView, piecePositions, Camera.main, from, to);
            AssertFeedback("Defenders to move", "Select a piece to see its moves.");

            TablutScenario scenario = ScriptableObject.CreateInstance<TablutScenario>();
            scenario.name = "Invalid Scenario";
            try
            {
                AssignScenario(scenario);
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex(
                    "Invalid Scenario.*exactly one king"));
                yield return RestartMatch();

                AssertFeedback("Attackers to move", "Select a piece to see its moves.");
                Assert.AreEqual(1, GetPiecesAt(piecePositions, TablutBoard.CastleSquare).Length);
                Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length);
                Assert.AreEqual(0, GetPiecesAt(piecePositions, to).Length);
            }
            finally
            {
                Object.Destroy(scenario);
            }
        }

        private static void AssignScenario(TablutScenario scenario)
        {
            SerializedObject controller = new(Object.FindFirstObjectByType<TablutMatchController>());
            controller.FindProperty("scenario").objectReferenceValue = scenario;
            controller.ApplyModifiedPropertiesWithoutUndo();
        }
#endif

        [UnityTest]
        public IEnumerator KeepsTheOpeningBoardBelowThePortraitMenu()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;
            Camera camera = Camera.main;
            ApplyFrame(camera, new Vector2(390, 666));
            yield return null;
            yield return null;

            RectTransform panel = GameObject.Find("Start Screen").GetComponent<RectTransform>();
            Vector3[] corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            float panelBottom = RectTransformUtility.WorldToScreenPoint(null, corners[0]).y;
            SetupPiecePositions positions = Object.FindFirstObjectByType<SetupPiecePositions>();
            for (int x = 0; x < TablutBoard.TotalHorizontalSquares; x++)
            {
                for (int y = 0; y < TablutBoard.TotalVerticalSquares; y++)
                {
                    BoardPosition square = new(x, y);
                    Vector3 world = positions.transform.TransformPoint(positions.GetLocalPosition(square));
                    float squareY = camera.WorldToScreenPoint(world).y;
                    Assert.That(squareY, Is.InRange(camera.pixelRect.yMin, panelBottom), $"Opening square {square}.");
                }
            }
        }

        [UnityTest]
        public IEnumerator CompactTutorialKeepsEveryLessonWithinTheViewportWidth()
        {
            yield return OpenPortraitTutorial();

            ScrollRect guide = GameObject.Find("Tutorial Scroll View").GetComponent<ScrollRect>();
            const int lessonCount = 6;
            for (int page = 0; page < lessonCount; page++)
            {
                Canvas.ForceUpdateCanvases();
                foreach (RectTransform item in guide.content)
                {
                    TMP_Text label = item.GetComponent<TMP_Text>();
                    if (label != null)
                    {
                        label.ForceMeshUpdate();
                        Assert.That(label.textBounds.min.x, Is.GreaterThanOrEqualTo(item.rect.xMin - 0.5f), label.name);
                        Assert.That(label.textBounds.max.x, Is.LessThanOrEqualTo(item.rect.xMax + 0.5f), label.name);
                        Assert.That(label.preferredHeight, Is.LessThanOrEqualTo(item.rect.height + 0.5f), label.name);
                    }

                    Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(guide.viewport, item);
                    Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(guide.viewport.rect.xMin - 0.5f), item.name);
                    Assert.That(bounds.max.x, Is.LessThanOrEqualTo(guide.viewport.rect.xMax + 0.5f), item.name);
                }

                if (page < lessonCount - 1)
                {
                    yield return Navigate("Next");
                }
            }
        }

        [UnityTest]
        public IEnumerator CompactTutorialScrollbarReachesTheLastItemAndResetsOnTheNextLesson()
        {
            yield return OpenPortraitTutorial();

            ScrollRect guide = GameObject.Find("Tutorial Scroll View").GetComponent<ScrollRect>();
            Scrollbar scrollbar = guide.verticalScrollbar;
            Assert.IsNotNull(scrollbar, "The compact tutorial must show a vertical scrollbar.");
            Assert.IsTrue(scrollbar.gameObject.activeInHierarchy);
            Assert.Greater(scrollbar.targetGraphic.color.a, 0.0f);
            Assert.That(scrollbar.value, Is.EqualTo(1.0f).Within(0.01f));
            Assert.Less(scrollbar.size, 1.0f);

            scrollbar.value = 0.0f;
            yield return null;
            Assert.That(guide.verticalNormalizedPosition, Is.EqualTo(0.0f).Within(0.01f));
            RectTransform lastItem = (RectTransform)guide.content.GetChild(guide.content.childCount - 1);
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(guide.viewport, lastItem);
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(guide.viewport.rect.yMin - 0.5f));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(guide.viewport.rect.yMax + 0.5f));

            yield return Navigate("Next");
            yield return null;
            Assert.That(scrollbar.value, Is.EqualTo(1.0f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator CompactTutorialScrollsWithTheWheelAndTrackpadOverTheGuide()
        {
            yield return OpenPortraitTutorial();

            ScrollRect guide = GameObject.Find("Tutorial Scroll View").GetComponent<ScrollRect>();
            System.Action restoreInputSettings = AllowInputWithoutGameViewFocus();
            Mouse mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                // A trackpad can send a fractional wheel delta instead of a whole notch.
                Vector2 viewportCenter = RectTransformUtility.WorldToScreenPoint(null, guide.viewport.position);
                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = viewportCenter,
                    scroll = new Vector2(0.0f, -0.25f)
                });
                yield return null;
                Assert.Less(guide.verticalNormalizedPosition, 1.0f);

                guide.verticalNormalizedPosition = 1.0f;
                Vector2 nextButton = RectTransformUtility.WorldToScreenPoint(null, GameObject.Find("Next").transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState
                {
                    position = nextButton,
                    scroll = new Vector2(0.0f, -120.0f)
                });
                yield return null;
                Assert.Less(guide.verticalNormalizedPosition, 1.0f, "The wheel should also work over the guide buttons.");
                Assert.AreEqual("1 / 6", GameObject.Find("Tutorial Progress").GetComponent<TMP_Text>().text);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                restoreInputSettings();
            }
        }

        [UnityTest]
        public IEnumerator CompactTutorialMovesInSmallStepsForTrackpadAndWheelInput()
        {
            yield return OpenPortraitTutorial();
            // The king capture lesson has enough content to measure a step without hitting the end.
            for (int page = 0; page < 3; page++)
            {
                yield return Navigate("Next");
            }
            yield return null;
            Canvas.ForceUpdateCanvases();

            ScrollRect guide = GameObject.Find("Tutorial Scroll View").GetComponent<ScrollRect>();
            EventSystem eventSystem = EventSystem.current;
            float wheelNotch = eventSystem.GetComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().scrollDeltaPerTick;
            PointerEventData scroll = new(eventSystem);
            Vector2 start = guide.content.anchoredPosition;

            scroll.scrollDelta = Vector2.down * (wheelNotch * 0.25f);
            ExecuteEvents.ExecuteHierarchy(guide.viewport.gameObject, scroll, ExecuteEvents.scrollHandler);
            float trackpadDistance = guide.content.anchoredPosition.y - start.y;
            Assert.That(trackpadDistance, Is.InRange(1.0f, 12.0f), "A small trackpad gesture should move only a few units.");

            scroll.scrollDelta = Vector2.up * (wheelNotch * 0.25f);
            ExecuteEvents.ExecuteHierarchy(guide.viewport.gameObject, scroll, ExecuteEvents.scrollHandler);
            Assert.That(guide.content.anchoredPosition.y, Is.EqualTo(start.y).Within(0.01f));

            scroll.scrollDelta = Vector2.down * wheelNotch;
            ExecuteEvents.ExecuteHierarchy(GameObject.Find("Next"), scroll, ExecuteEvents.scrollHandler);
            float wheelDistance = guide.content.anchoredPosition.y - start.y;
            Assert.That(wheelDistance, Is.InRange(24.0f, 48.0f), "A mouse wheel notch should move roughly one line.");
        }

        [UnityTest]
        public IEnumerator CompactTutorialArrowKeysScrollWithoutMovingButtonFocus()
        {
            yield return OpenPortraitTutorial();

            ScrollRect guide = GameObject.Find("Tutorial Scroll View").GetComponent<ScrollRect>();
            GameObject next = EventSystem.current.currentSelectedGameObject;
            Assert.AreSame(GameObject.Find("Next"), next);
            System.Action restoreInputSettings = AllowInputWithoutGameViewFocus();
            Keyboard keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow));
                yield return null;
                yield return null;
                float scrollAfterDown = guide.verticalNormalizedPosition;
                Assert.Less(scrollAfterDown, 1.0f);
                Assert.AreSame(next, EventSystem.current.currentSelectedGameObject);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
                yield return null;
                yield return null;
                Assert.Greater(guide.verticalNormalizedPosition, scrollAfterDown);
                Assert.AreSame(next, EventSystem.current.currentSelectedGameObject);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow));
                yield return null;
                yield return null;
                Assert.AreSame(GameObject.Find("Back"), EventSystem.current.currentSelectedGameObject);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                restoreInputSettings();
            }
        }

        private static System.Action AllowInputWithoutGameViewFocus()
        {
            InputSettings settings = InputSystem.settings;
            InputSettings.BackgroundBehavior backgroundBehavior = settings.backgroundBehavior;
            // The batch runner still needs to forward virtual device input to the game.
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSettings.EditorInputBehaviorInPlayMode editorBehavior = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            return () =>
            {
                settings.backgroundBehavior = backgroundBehavior;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = editorBehavior;
#endif
            };
        }

        private static IEnumerator OpenPortraitTutorial()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            TablutResponsiveUI responsive = Object.FindFirstObjectByType<TablutResponsiveUI>();
            responsive.enabled = false;
            Rect pixels = responsive.GetComponent<Canvas>().pixelRect;
            Vector2 phoneSize = new(320.0f, 568.0f);
            // Fit the phone-shaped viewport inside the test runner's actual Game view.
            Vector2 safeSize = phoneSize * Mathf.Min(pixels.width / phoneSize.x, pixels.height / phoneSize.y);
            Vector2 safeFraction = new(safeSize.x / pixels.width, safeSize.y / pixels.height);
            Rect safeViewport = new((Vector2.one - safeFraction) * 0.5f, safeFraction);
            typeof(TablutResponsiveUI).GetMethod("ApplyViewport",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .Invoke(responsive, new object[] { safeSize, Mathf.RoundToInt(safeSize.y), safeViewport });

            yield return Navigate("How to Play");
            yield return null;
        }

        [UnityTest]
        public IEnumerator OpensTheTutorialAndResumesTheSameMatch()
        {
            yield return SceneManager.LoadSceneAsync("TablutGameplayScene");
            yield return null;

            CanvasGroup hud = GameObject.Find("Attackers to move").GetComponentInParent<CanvasGroup>();
            Assert.AreEqual(0.0f, hud.alpha);
            Assert.IsFalse(hud.blocksRaycasts);
            yield return Navigate("How to Play");
            Assert.IsNotNull(GameObject.Find("Starting Board Diagram"));
            Assert.AreEqual("1 / 6", GameObject.Find("Tutorial Progress").GetComponent<TMP_Text>().text);
            yield return Navigate("Next");
            Assert.IsNotNull(GameObject.Find("Rules Movement Diagram"));
            Assert.IsNull(GameObject.Find("Starting Board Diagram"));
            yield return Navigate("Next");
            Assert.IsNotNull(GameObject.Find("Rules Pawn Capture Diagram"));
            yield return Navigate("Back");
            Assert.IsNotNull(GameObject.Find("Rules Movement Diagram"));
            yield return Navigate("Next");
            yield return Navigate("Next");
            Assert.IsNotNull(GameObject.Find("King on Throne Diagram"));
            Assert.IsNotNull(GameObject.Find("King Beside Throne Diagram"));
            Assert.IsNotNull(GameObject.Find("King Away from Throne Diagram"));
            yield return Navigate("Next");
            Assert.IsNotNull(GameObject.Find("Rules Escape Diagram"));
            yield return Navigate("Next");
            Assert.IsNotNull(GameObject.Find("Tabletop Rule Differences"));
            Assert.AreEqual("6 / 6", GameObject.Find("Tutorial Progress").GetComponent<TMP_Text>().text);
            Assert.AreEqual("Done", GameObject.Find("Next").GetComponentInChildren<TMP_Text>().text);
            yield return Navigate("Next");
            Assert.IsNull(GameObject.Find("Full Rules"));
            yield return Navigate("Play Local");

            TablutBoardView boardView = Object.FindFirstObjectByType<TablutBoardView>();
            SetupPiecePositions piecePositions = boardView.GetComponent<SetupPiecePositions>();
            BoardPosition from = new(0, 3);
            BoardPosition to = new(0, 2);
            yield return MovePiece(boardView, piecePositions, Camera.main, from, to);
            yield return Navigate("Menu");
            Assert.AreEqual(0.0f, hud.alpha);
            Assert.IsFalse(hud.blocksRaycasts);
            yield return Navigate("How to Play");
            Assert.IsNotNull(GameObject.Find("Starting Board Diagram"));
            yield return Navigate("Next");
            yield return Navigate("Back");
            yield return Navigate("Back");
            Assert.IsNull(GameObject.Find("Full Rules"));
            yield return Navigate("Resume");
            Assert.AreEqual(1.0f, hud.alpha);
            Assert.IsTrue(hud.blocksRaycasts);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, from).Length);
            Assert.AreEqual(1, GetPiecesAt(piecePositions, to).Length);
            AssertFeedback("Defenders to move", "Select a piece to see its moves.");

            yield return Navigate("Menu");
            yield return Navigate("Main Menu");
            Assert.IsNotNull(GameObject.Find("Play Local"));
        }

        private static IEnumerator WaitForBoard(System.Func<bool> condition)
        {
            yield return new WaitUntil(condition, System.TimeSpan.FromSeconds(3),
                () => Assert.Fail("The board did not finish updating."));
        }

        private static IEnumerator Navigate(string name)
        {
            // A win or another button can open a new canvas panel during this frame.
            yield return null;
            GameObject button = GameObject.Find(name);
            Assert.IsNotNull(button, $"Button {name} is missing.");
            Canvas.ForceUpdateCanvases();
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
            ClickAt(point, button);
        }

        private static IEnumerator RestartMatch()
        {
            if (GameObject.Find("Play Again") != null)
            {
                yield return Navigate("Play Again");
                yield break;
            }

            yield return Navigate("Menu");
            yield return Navigate("Restart Match");
        }

        private static void AssertFeedback(string turn, string move)
        {
            TMP_Text turnText = GameObject.Find("Attackers to move").GetComponent<TMP_Text>();
            TMP_Text moveText = GameObject.Find("Select a piece to see its moves.").GetComponent<TMP_Text>();
            Assert.AreEqual(turn, turnText.text);
            Assert.AreEqual(move, moveText.text);
        }

        private static IEnumerator MovePiece(TablutBoardView boardView, SetupPiecePositions piecePositions, Camera camera,
            BoardPosition from, BoardPosition to)
        {
            Assert.AreEqual(1, GetPiecesAt(piecePositions, from).Length, $"No piece to move at {from}.");
            TMP_Text turn = GameObject.Find("Attackers to move").GetComponent<TMP_Text>();
            string previousTurn = turn.text;
            ClickSquare(boardView, piecePositions, camera, from);
            ClickSquare(boardView, piecePositions, camera, to);
            yield return WaitForBoard(() => turn.text != previousTurn);
            Assert.AreEqual(0, GetPiecesAt(piecePositions, from).Length, $"Piece did not move from {from} to {to}.");
        }

        private static GameObject[] GetPiecesAt(SetupPiecePositions piecePositions, BoardPosition square)
        {
            System.Collections.Generic.List<GameObject> pieces = new();
            Vector3 localPosition = piecePositions.GetLocalPosition(square);
            foreach (Transform child in piecePositions.transform)
            {
                if (child.gameObject.activeSelf && child.localPosition == localPosition
                    && child.GetComponent<LineRenderer>() == null)
                {
                    pieces.Add(child.gameObject);
                }
            }

            return pieces.ToArray();
        }

        private static void ClickSquare(TablutBoardView boardView, SetupPiecePositions piecePositions, Camera camera, BoardPosition square)
        {
            Vector3 worldPosition = piecePositions.transform.TransformPoint(piecePositions.GetLocalPosition(square));
            Vector3 screenPosition = camera.WorldToScreenPoint(worldPosition);
            Assert.Greater(screenPosition.z, 0f, $"Square {square} is behind the camera.");

            ClickAt(screenPosition, boardView.gameObject);
        }

        private static void ClickAt(Vector2 screenPosition, GameObject expectedTarget)
        {
            EventSystem eventSystem = EventSystem.current;
            PointerEventData pointer = new(eventSystem) { position = screenPosition };
            System.Collections.Generic.List<RaycastResult> hits = new();

            // Use the first hit so an overlapping UI element can block the board click.
            eventSystem.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, $"No object was hit at {screenPosition}.");
            Assert.AreSame(expectedTarget, hits[0].gameObject);

            pointer.pointerCurrentRaycast = hits[0];
            Assert.IsTrue(ExecuteEvents.Execute(hits[0].gameObject, pointer, ExecuteEvents.pointerClickHandler));
        }
    }
}
