using Fusion;
using Fusion.Addons.SimpleKCC;
using System.Collections.Generic;
using UnityEngine;

namespace Starter.ThirdPersonCharacter
{
	/// <summary>
	/// Main player scrip - controls player movement and animations.
	/// </summary>
	public sealed class Player : NetworkBehaviour
	{
		[Header("References")]
		public SimpleKCC KCC;
		public PlayerInput PlayerInput;
		public Animator Animator;
		public Transform CameraPivot;
		public Transform CameraHandle;


		[Header("Movement Setup")]
		public float WalkSpeed = 2f;
		public float SprintSpeed = 5f;
		public float JumpImpulse = 10f;
		public float UpGravity = 25f;
		public float DownGravity = 40f;
		public float RotationSpeed = 8f;

		[Header("Movement Accelerations")]
		public float GroundAcceleration = 55f;
		public float GroundDeceleration = 25f;
		public float AirAcceleration = 25f;
		public float AirDeceleration = 1.3f;

		[Header("Sounds")]
		public AudioClip[] FootstepAudioClips;
		public AudioClip LandingAudioClip;
		[Range(0f, 1f)]
		public float FootstepAudioVolume = 0.5f;

		[Networked]
		private NetworkBool _isJumping { get; set; }

		private Vector3 _moveVelocity;

		private DuelManager _duelManager; // DuelManager 참조 변수 추가

		// Animation IDs
		private int _animIDSpeed;
		private int _animIDGrounded;
		private int _animIDJump;
		private int _animIDFreeFall;
		private int _animIDMotionSpeed;
		private int _animIDCast;
		private int _animIDCastTrigger;
		private int _hHitReact;
		private int _hDead;
		private int _hDoWinReaction;
		private int _hWinReactionIndex;


        private GameObject _settingsPanel;

		// 접속 중 플레이어 모음
		public static readonly List<Player> All = new();

		public override void Spawned() => All.Add(this);
		public override void Despawned(NetworkRunner r, bool hasState) => All.Remove(this);

		// 2인 기준: 나와 다른 한 명 반환 (없으면 null)
		public static Player GetOther(Player me)
			=> All.Find(p => p != null && p.Object.InputAuthority != me.Object.InputAuthority);

		public override void FixedUpdateNetwork()
		{
			ProcessInput(PlayerInput.CurrentInput);

			if (KCC.IsGrounded)
			{
				// Stop jumping
				_isJumping = false;
			}

			PlayerInput.ResetInput();
		}

		public override void Render()
		{
			Animator.SetFloat(_animIDSpeed, KCC.RealSpeed, 0.15f, Time.deltaTime);
			Animator.SetFloat(_animIDMotionSpeed, 1f);
			Animator.SetBool(_animIDJump, _isJumping);
			Animator.SetBool(_animIDGrounded, KCC.IsGrounded);
			Animator.SetBool(_animIDFreeFall, KCC.RealVelocity.y < -10f);
			if (_duelManager != null)
				Animator.SetBool(_animIDCast, _duelManager.IsCasting);
		}

		private void Awake()
		{
			AssignAnimationIDs();
			_duelManager = GetComponent<DuelManager>(); // 컴포넌트 가져오기
            _settingsPanel = FindSettingsPanel();
			Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
		}

		private void LateUpdate()
		{
            // Only local player needs to update the camera
            // Note: In shared mode the local player has always state authority over player's objects.
            if (!Object || !Object.HasInputAuthority)
                return;

            // --- 마우스 입력 처리 로직 (InputManager를 통한 UI 상태 확인) ---
            if (_duelManager != null)
            {
				// InputManager가 있으면 UI 상태를 확인하여 게임 입력 제어
				bool canProcessGameInput = true;
				if (Starter.InputManager.Instance != null)
				{
					canProcessGameInput = !Starter.InputManager.Instance.IsUIActive();
				}

				if (LoadingOverlay.IsOpen) return;
				if (_settingsPanel != null && _settingsPanel.activeSelf) return;

				if (canProcessGameInput)
				{
					if (Input.GetMouseButtonDown(0)) // 마우스 좌클릭을 누르면
					{
						_duelManager.StartCasting();
					}
					else if (Input.GetMouseButtonUp(0)) // 마우스 좌클릭을 떼면
					{
						_duelManager.StopCastingAndAttack();
                    }
				}
			}
			// ---------------------------------

			// Update camera pivot and transfer properties from camera handle to Main Camera.
			CameraPivot.rotation = Quaternion.Euler(PlayerInput.CurrentInput.LookRotation);
			Camera.main.transform.SetPositionAndRotation(CameraHandle.position, CameraHandle.rotation);
		}

		private void ProcessInput(GameplayInput input)
		{
			float jumpImpulse = 0f;

			if (_duelManager != null && _duelManager.IsCasting)
			{
				_moveVelocity = Vector3.zero;
				KCC.SetGravity(DownGravity);
				KCC.Move(Vector3.zero, 0f);
				return;
			}

			// Comparing current input buttons to previous input buttons - this prevents glitches when input is lost
			if (KCC.IsGrounded && input.Jump)
			{
				// Set world space jump vector
				jumpImpulse = JumpImpulse;
				_isJumping = true;
			}

			// It feels better when the player falls quicker
			KCC.SetGravity(KCC.RealVelocity.y >= 0f ? UpGravity : DownGravity);

			float speed = input.Sprint ? SprintSpeed : WalkSpeed;

			var lookRotation = Quaternion.Euler(0f, input.LookRotation.y, 0f);
			// Calculate correct move direction from input (rotated based on camera look)
			var moveDirection = lookRotation * new Vector3(input.MoveDirection.x, 0f, input.MoveDirection.y);
			var desiredMoveVelocity = moveDirection * speed;

			float acceleration;
			if (desiredMoveVelocity == Vector3.zero)
			{
				// No desired move velocity - we are stopping
				acceleration = KCC.IsGrounded ? GroundDeceleration : AirDeceleration;
			}
			else
			{
				// Rotate the character towards move direction over time
				var currentRotation = KCC.TransformRotation;
				var targetRotation = Quaternion.LookRotation(moveDirection);
				var nextRotation = Quaternion.Lerp(currentRotation, targetRotation, RotationSpeed * Runner.DeltaTime);

				KCC.SetLookRotation(nextRotation.eulerAngles);

				acceleration = KCC.IsGrounded ? GroundAcceleration : AirAcceleration;
			}

			_moveVelocity = Vector3.Lerp(_moveVelocity, desiredMoveVelocity, acceleration * Runner.DeltaTime);

			// Ensure consistent movement speed even on steep slope
			if (KCC.ProjectOnGround(_moveVelocity, out var projectedVector))
			{
				_moveVelocity = projectedVector;
			}

			KCC.Move(_moveVelocity, jumpImpulse);
		}

		private void AssignAnimationIDs()
		{
			_animIDSpeed = Animator.StringToHash("Speed");
			_animIDGrounded = Animator.StringToHash("Grounded");
			_animIDJump = Animator.StringToHash("Jump");
			_animIDFreeFall = Animator.StringToHash("FreeFall");
			_animIDMotionSpeed = Animator.StringToHash("MotionSpeed");
			_animIDCast = Animator.StringToHash("Cast");
			_animIDCastTrigger = Animator.StringToHash("CastTrigger");
			_hHitReact = Animator.StringToHash("HitReact");
			_hDead = Animator.StringToHash("Dead");
			_hDoWinReaction = Animator.StringToHash("DoWinReaction");
			_hWinReactionIndex = Animator.StringToHash("WinReactionIndex");
		}

		// Animation event
		private void OnFootstep(AnimationEvent animationEvent)
		{
			// if (animationEvent.animatorClipInfo.weight < 0.5f)
			// 	return;

			// if (FootstepAudioClips.Length > 0)
			// {
			// 	var index = Random.Range(0, FootstepAudioClips.Length);
			// 	AudioSource.PlayClipAtPoint(FootstepAudioClips[index], KCC.Position, FootstepAudioVolume);
			// }
		}

		// Animation event
		private void OnLand(AnimationEvent animationEvent)
		{
			// AudioSource.PlayClipAtPoint(LandingAudioClip, KCC.Position, FootstepAudioVolume);
		}

		/// <summary>
		/// Settings 패널을 찾는 통합 메서드
		/// </summary>
		private GameObject FindSettingsPanel()
		{
			// 활성화된 Settings 직접 찾기
			GameObject settings = GameObject.Find("Settings");
			if (settings != null)
			{
				return settings;
			}

			// InGameCanvas 하위에서 찾기
			GameObject[] canvasCandidates = {
				GameObject.Find("InGameCanvas"),
				GameObject.Find("InGameCanvas ")
			};

			foreach (GameObject canvas in canvasCandidates)
			{
				if (canvas != null)
				{
					Transform settingsTransform = canvas.transform.Find("Settings");
					if (settingsTransform != null)
					{
						return settingsTransform.gameObject;
					}

					settings = FindInChildren(canvas.transform, "Settings");
					if (settings != null)
					{
						return settings;
					}
				}
			}

			// 비활성화된 오브젝트 포함 전역 검색
			GameObject[] allObjects = Resources.FindObjectsOfTypeAll<GameObject>();
			foreach (GameObject obj in allObjects)
			{
				if (obj.name == "Settings" && obj.scene.name != "" && obj.hideFlags == HideFlags.None)
				{
					return obj;
				}
			}

			return null;
		}

		/// <summary>
		/// Transform의 모든 하위 오브젝트에서 이름으로 검색
		/// </summary>
		private GameObject FindInChildren(Transform parent, string name)
		{
			for (int i = 0; i < parent.childCount; i++)
			{
				Transform child = parent.GetChild(i);
				if (child.name == name)
				{
					return child.gameObject;
				}

				// 재귀적으로 하위 오브젝트 검색
				GameObject found = FindInChildren(child, name);
				if (found != null)
				{
					return found;
				}
			}
			return null;
		}

		public void PlayHitReact()
		{
			Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
			Animator.ResetTrigger(_hHitReact);
			Animator.SetTrigger(_hHitReact);
		}

		public void PlayDeath()
		{
			Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
			Animator.SetBool(_hDead, true);
		}

		public void PlayWinReaction(int index = -1)
		{
			if (index < 0) index = Random.Range(0, 3); // 0~2
			Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
			Animator.SetInteger(_hWinReactionIndex, index);
			Animator.ResetTrigger(_hDoWinReaction);
			Animator.SetTrigger(_hDoWinReaction);
		}
		
		// 씬 전환 시 애니메이터 업데이트 모드를 Normal로 복원 메서드 미리 추가
		public void ResetAnimatorUpdateMode()
		{
			Animator.updateMode = AnimatorUpdateMode.Normal;
		}
    }
}
