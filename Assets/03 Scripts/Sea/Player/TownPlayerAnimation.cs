using UniRx;
using UnityEngine;

public class TownPlayerAnimation : PlayerMovementAnimation
{
    RuntimeAnimatorController baseController;

    private void Start()
    {
        if( _anim != null )
            baseController = _anim.runtimeAnimatorController;

        if( UserManager.Ins != null )
        {
            UserManager.Ins.OnSkinEquipChanged.Subscribe( _ =>
            {
                ReflashSkin();
            } ).AddTo( this );
        }

        ReflashSkin();
    }

    private void OnEnable()
    {
        if( baseController != null )
            ReflashSkin();
    }

    void ReflashSkin()
    {
        if( _anim == null || baseController == null )
            return;

        var equipInfo = UserManager.Ins != null ? UserManager.Ins.equipInfo : null;
        int skinID = equipInfo != null ? equipInfo.EquipSKin : 0;
        RuntimeAnimatorController controller = baseController;
        if( skinID != 0 && skinID != 80001 && equipInfo.SkinEquipData != null && equipInfo.SkinEquipData.Contains( skinID ) )
        {
            var skinController = Resources.Load<RuntimeAnimatorController>( string.Format( "SkinAnimations/SK_{0}_Town", skinID ) );
            if( skinController != null )
                controller = skinController;
            else
                Debug.LogError( $"마을 스킨 애니메이션이 없습니다. SkinID: {skinID}" );
        }

        _anim.runtimeAnimatorController = controller;
        if( _anim.isActiveAndEnabled )
            _anim.Update( 0 );
    }

    public override void ApplyMovement(Vector2 direction)
    {
        bool moving = direction != Vector2.zero;
        SetMoving(moving);
        if (_anim == null) return;

        int moveDir = 0;
        if (moving)
        {
            if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y))
            {
                moveDir = 1;
                if (_sr != null)
                    _sr.flipX = direction.x < 0f;
            }
            else
            {
                if( _sr != null )
                    _sr.flipX = false;
                moveDir = direction.y > 0f ? 2 : 3;
            }
        }
        else if( _sr != null )
        {
            _sr.flipX = false;
        }

        _anim.SetInteger("moveDir", moveDir);
    }
}
