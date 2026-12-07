using System.Collections;
using Junnav.KingOfTablut.Gameplay;
using UnityEngine;

namespace Junnav.KingOfTablut
{
    public class TablutMatchController : MonoBehaviour
    {
        [SerializeField] private TablutBoardView boardView;
        [SerializeField] private TablutScenario scenario;
        [SerializeField] private bool playAgainstComputer;
        [SerializeField] private int opponentSeed;
        [SerializeField] private TablutMatchMenu menu;
        [SerializeField] private TablutMatchHud matchHud;

        private TablutGameMode gameMode;
        private RandomTablutOpponent opponent;
        private TablutPlayer? computerSide;
        private BoardPosition? selectedSquare;
        private Coroutine moveAnimation;
        private MoveResult? pendingMove;

        private void OnEnable()
        {
            boardView.SquareClicked += SelectSquare;
            // If the view was disabled mid-move, the rules have already applied the move.
            if (pendingMove.HasValue)
            {
                boardView.ShowPieces(gameMode);
                FinishMove(pendingMove.Value);
            }
            else if (gameMode != null)
            {
                ResumeMatch();
            }
        }

        private void OnDisable()
        {
            boardView.SquareClicked -= SelectSquare;
            StopMoveAnimation();
        }

        private void Start()
        {
            // Keep the Inspector's default computer mode for matches started without the side picker.
            computerSide = playAgainstComputer ? TablutPlayer.Defender : null;
            if (menu != null)
            {
                ShowOpeningPosition();
                matchHud?.Bind(menu);
                menu.Bind(this, matchHud);
                return;
            }
            RestartMatch();
        }

        internal void StartMatch(TablutPlayer? computerSide)
        {
            this.computerSide = computerSide;
            RestartMatch();
        }

        public void RestartMatch()
        {
            SetPosition(CreateMatch());
            opponent = computerSide.HasValue ? new RandomTablutOpponent(opponentSeed) : null;
            ResumeMatch();
        }

        internal void ShowOpeningPosition()
        {
            // The title board shows the standard opening. An assigned scenario starts when the player starts a match.
            opponent = null;
            SetPosition(new TablutGameMode());
        }

        private void SetPosition(TablutGameMode position)
        {
            StopMoveAnimation();
            pendingMove = null;
            gameMode = position;
            selectedSquare = null;
            boardView.ClearSelection();
            boardView.ShowPieces(gameMode);
            UpdateTurnText(gameMode.GameState);
            matchHud?.ShowFeedback("Select a piece to see its moves.");
        }

        internal void ResumeMatch()
        {
            if (!pendingMove.HasValue && isActiveAndEnabled && (menu == null || menu.IsPlaying))
            {
                PlayComputerTurn();
            }
        }

        private void StopMoveAnimation()
        {
            if (moveAnimation != null)
            {
                StopCoroutine(moveAnimation);
                moveAnimation = null;
            }
        }

        private TablutGameMode CreateMatch()
        {
            if (scenario != null)
            {
                if (scenario.TryCreateMatch(out TablutGameMode match, out string error))
                {
                    return match;
                }

                Debug.LogWarning($"Scenario '{scenario.ScenarioName}' is invalid. {error} Starting a standard match.", scenario);
            }

            return new TablutGameMode();
        }

        private void SelectSquare(BoardPosition position)
        {
            if (pendingMove.HasValue || (menu != null && !menu.IsPlaying)
                || gameMode.GameState != GameState.Playing || IsComputerTurn())
            {
                return;
            }

            if (position == selectedSquare)
            {
                selectedSquare = null;
                boardView.ClearSelection();
                matchHud?.ShowFeedback("Select a piece to see its moves.");
                return;
            }

            if (gameMode.CanSelectPiece(position))
            {
                selectedSquare = position;
                System.Collections.Generic.IReadOnlyList<BoardPosition> destinations = gameMode.GetLegalDestinations(position);
                boardView.ShowSelection(position, destinations);
                matchHud?.ShowFeedback(destinations.Count == 0 ? "This piece has no legal moves." : "Select a marked square.");
                return;
            }

            if (!selectedSquare.HasValue)
            {
                matchHud?.ShowFeedback("Select one of your pieces first.");
                return;
            }

            TryMovePiece(selectedSquare.Value, position);
        }

        private bool IsComputerTurn()
        {
            return opponent != null && gameMode.CurrentPlayer == computerSide;
        }

        private void PlayComputerTurn()
        {
            if (!IsComputerTurn() || gameMode.GameState != GameState.Playing)
            {
                return;
            }

            if (opponent.TryChooseMove(gameMode, out TablutMove move))
            {
                TryMovePiece(move.From, move.To);
            }
            else
            {
                matchHud?.ShowFeedback("The computer has no legal moves.");
            }
        }

        private void TryMovePiece(BoardPosition from, BoardPosition to)
        {
            MoveResult result = gameMode.MovePieceWithResult(from, to);
            if (!result.Succeeded)
            {
                matchHud?.ShowFeedback(GetInvalidMoveText(result.RejectionReason));
                return;
            }

            selectedSquare = null;
            boardView.ClearSelection();
            matchHud?.ShowFeedback("Move in progress.");
            // Wait for the animation before letting either side act on the new turn.
            pendingMove = result;
            moveAnimation = StartCoroutine(AnimateMove(from, to, result));
        }

        private IEnumerator AnimateMove(BoardPosition from, BoardPosition to, MoveResult result)
        {
            yield return boardView.AnimateMove(gameMode, from, to, result.Captures);

            moveAnimation = null;
            FinishMove(result);
        }

        private void FinishMove(MoveResult result)
        {
            pendingMove = null;
            UpdateTurnText(result.GameState);

            int captureCount = result.Captures.Count;
            matchHud?.ShowFeedback(result.Message switch
            {
                MoveMessage.CapturedDefenderKing => "The attackers captured the king.",
                MoveMessage.CapturedDefenderPawn when captureCount > 1 => $"{captureCount} defenders were captured.",
                MoveMessage.CapturedDefenderPawn => "A defender was captured.",
                MoveMessage.CapturedAttackerPawn when captureCount > 1 => $"{captureCount} attackers were captured.",
                MoveMessage.CapturedAttackerPawn => "An attacker was captured.",
                _ => result.GameState == GameState.WhiteWon ? "The king reached the edge." : "Select a piece to see its moves."
            });

            if (result.GameState != GameState.Playing)
            {
                menu?.ShowResult(result.GameState);
            }
            else
            {
                ResumeMatch();
            }
        }

        private void UpdateTurnText(GameState gameState)
        {
            matchHud?.ShowTurn(gameState switch
            {
                GameState.BlackWon => "Attackers win",
                GameState.WhiteWon => "Defenders win",
                _ => gameMode.CurrentPlayer == TablutPlayer.Attacker ? "Attackers to move" : "Defenders to move"
            });
        }

        private static string GetInvalidMoveText(InvalidMoveMessage message)
        {
            return message switch
            {
                InvalidMoveMessage.OnlyOrthogonalMovementAllowed => "Move along a row or column.",
                InvalidMoveMessage.OccupiedSpace => "That square is occupied.",
                InvalidMoveMessage.CannotJumpOverPieces => "Another piece blocks the path.",
                InvalidMoveMessage.CannotMoveIntoCastleSquare => "The throne blocks this move.",
                _ => "Choose a marked square."
            };
        }
    }
}
