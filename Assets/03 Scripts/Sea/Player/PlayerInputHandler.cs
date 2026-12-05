using UnityEngine;

public class PlayerInputHandler : MonoBehaviour
{
    [SerializeField] private bool _useKeyboardForDebug = true;
    [SerializeField] private FloatingJoystick _moveJoystick;

    public Vector2 Move { get; private set; }

#if ENABLE_LEGACY_INPUT_MANAGER && !UNITY_EDITOR
    private bool _isDungeonPlayer;

    private void Awake()
    {
        _isDungeonPlayer = TryGetComponent<DungeonCombatInput>( out _ );
    }
#endif

    private void Update()
    {
        Move = ReadMoveInput();
    }

    public Vector2 ReadMoveInput()
    {
        if (!isActiveAndEnabled) return Vector2.zero;

#if ENABLE_LEGACY_INPUT_MANAGER
#if UNITY_EDITOR
        if( _useKeyboardForDebug )
#else
        if( _useKeyboardForDebug && !_isDungeonPlayer )
#endif
        {
            var keyboard = new Vector2( Input.GetAxisRaw( "Horizontal" ), Input.GetAxisRaw( "Vertical" ) );
            if( keyboard.sqrMagnitude > 0.0001f )
                return Vector2.ClampMagnitude( keyboard, 1f );
        }
#endif

        return _moveJoystick != null ? _moveJoystick.Direction : Vector2.zero;
    }

    private void OnDisable()
    {
        Move = Vector2.zero;
        if (_moveJoystick != null)
            _moveJoystick.CancelInput();
    }
}
