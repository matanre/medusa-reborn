using System;
using System.Collections;
using Assets.Scripts.Cameras;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
#endif

namespace Assets.Scripts.Player
{
	public class PlayerInputs : MonoBehaviour
	{
		[Header("Character Input Values")]
		public Vector2 move;
		public Vector2 look;
		public bool jump;
		public bool sprint;
		public bool crawl;
		public bool gaze;

		[Header("Movement Settings")]
		public bool analogMovement;
		public bool lookFromTouch;

		[Header("Mouse Cursor Settings")]
		public bool cursorLocked = true;
		public bool cursorInputForLook = true;

		private bool _crawlToggleRequested;

		/// <summary>
		/// Invokes whenever the player STARTS moving (from idle/cutscene)
		/// </summary>
        public event Action OnLocomotionStarted;
        private bool _isLocomoting;

#if ENABLE_INPUT_SYSTEM
        public void OnMove(InputValue value)
        {
            Vector2 input = value.Get<Vector2>();

            bool hasMovementInput = input.sqrMagnitude > 0.01f;

            if (hasMovementInput && !_isLocomoting)
            {
                _isLocomoting = true;
                OnLocomotionStarted?.Invoke();
            }
            else if (!hasMovementInput)
            {
                _isLocomoting = false;
            }

            MoveInput(input);
        }

        public void OnLook(InputValue value)
		{
			//if (cursorInputForLook)
			//{
			//	lookFromTouch = false;
			//	LookInput(value.Get<Vector2>());
			//}
		}

		public void OnJump(InputValue value)
		{
			JumpInput(value.isPressed);
		}

		public void OnCrouch(InputValue value)
		{
			if (value.isPressed)
				_crawlToggleRequested = true;
		}

		public bool ConsumeCrawlRequest()
		{
			bool requested = _crawlToggleRequested;
			_crawlToggleRequested = false;
			return requested;
		}

		public void OnSprint(InputValue value)
		{
			SprintInput(value.isPressed);
		}

        public void OnAttack(InputValue value)
        {
            GazeInput(value.isPressed);
        }

        public bool ConsumeGazeRequest()
        {
            bool requested = gaze;
            gaze = false;
            return requested;
        }
#endif


        public void MoveInput(Vector2 newMoveDirection)
		{
			move = newMoveDirection;
		}

		public void LookInput(Vector2 newLookDirection)
		{
			look = newLookDirection;
		}

		public void JumpInput(bool newJumpState)
		{
			jump = newJumpState;
		}

		public void CrawlInput(bool newCrawlState)
		{
			crawl = newCrawlState;
		}

		public void SprintInput(bool newSprintState)
		{
			sprint = newSprintState;
		}

        private void GazeInput(bool isPressed)
        {
            if (isPressed)
                gaze = true;
        }

        

        private void OnApplicationFocus(bool hasFocus)
		{
			SetCursorState(cursorLocked);
		}

		private void SetCursorState(bool newState)
		{
			Cursor.lockState = newState ? CursorLockMode.Locked : CursorLockMode.None;
		}
	}
}