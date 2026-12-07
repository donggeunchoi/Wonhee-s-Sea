# 상점 스크롤 회귀 검증 코드 — 2026-12-07

독립 Unity 복사본 Assets/Editor/ShopScrollChecks.cs에 아래 코드를 저장하고 -batchmode -executeMethod ShopScrollChecks.Run으로 실행한다. 원본 프리팹의 ScrollRect/Viewport/Content를 사용하며 상품 데이터는 20개 이미지로 대체한다. 실서버 로그인·실기기 터치 검증이 아니다. Canvas 갱신 30프레임 후 검사한다.

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ShopScrollChecks
{
    static int frames;
    static ShopScrollChecks()
    {
        EditorApplication.update += () =>
        {
            if( SessionState.GetBool( "ShopScrollQA", false ) && EditorApplication.isPlaying && ++frames > 20 )
            {
                SessionState.SetBool( "ShopScrollQA", false );
                RunChecks();
            }
        };
    }
    public static void Run()
    {
        SessionState.SetBool( "ShopScrollQA", true );
        UnityEditor.SceneManagement.EditorSceneManager.NewScene( UnityEditor.SceneManagement.NewSceneSetup.EmptyScene );
        EditorApplication.isPlaying = true;
    }
    static void RunChecks()
    {
        var lines = new List<string>();
        try
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>( "Assets/05 Prefabs/UI/PopupBoxStore.prefab" );
            if( prefab == null ) throw new Exception( "Prefab missing" );
            var source = prefab.GetComponentInChildren<ScrollRect>( true );
            var canvasObject = new GameObject( "ScrollQA", typeof( Canvas ), typeof( GraphicRaycaster ) );
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var eventSystem = new GameObject( "Events", typeof( EventSystem ) ).GetComponent<EventSystem>();
            var scroll = UnityEngine.Object.Instantiate( source.gameObject, canvasObject.transform ).GetComponent<ScrollRect>();
            foreach( var behaviour in scroll.GetComponentsInChildren<MonoBehaviour>( true ) )
            {
                if( behaviour == null ) throw new Exception( "Missing script" );
                if( behaviour.GetType().Assembly == typeof( PopupBoxShop ).Assembly ) behaviour.enabled = false;
            }
            foreach( Transform child in scroll.content ) child.gameObject.SetActive( false );
            var rect = ( RectTransform ) scroll.transform;
            rect.anchorMin = rect.anchorMax = new Vector2( 0.5f, 0.5f );
            rect.sizeDelta = new Vector2( 600f, 700f );
            rect.anchoredPosition = Vector2.zero;
            for( int i = 0; i < 20; i++ )
            {
                var card = new GameObject( "Card" + i, typeof( RectTransform ), typeof( Image ) );
                card.transform.SetParent( scroll.content, false );
                card.GetComponent<Image>().raycastTarget = false;
            }
            scroll.gameObject.SetActive( true );
            LayoutRebuilder.ForceRebuildLayoutImmediate( scroll.content );
            Canvas.ForceUpdateCanvases();
            Action verify = () =>
            {
            try
            {
            var point = RectTransformUtility.WorldToScreenPoint( null, scroll.viewport.TransformPoint( scroll.viewport.rect.center ) );
            var data = new PointerEventData( eventSystem ) { position = point, button = PointerEventData.InputButton.Left };
            var hits = new List<RaycastResult>();
            eventSystem.RaycastAll( data, hits );
            if( hits.Count == 0 ) throw new Exception( "No viewport raycast depth=" + scroll.viewport.GetComponent<Image>().depth + " cull=" + scroll.viewport.GetComponent<Image>().canvasRenderer.cull + " rect=" + scroll.viewport.rect + " screen=" + Screen.width + "x" + Screen.height );
            var target = ExecuteEvents.GetEventHandler<IDragHandler>( hits[ 0 ].gameObject );
            if( target != scroll.gameObject ) throw new Exception( "Drag does not reach ScrollRect" );
            lines.Add( "PASS transparent viewport raycast reaches original ScrollRect" );
            var image = scroll.viewport.GetComponent<Image>();
            image.enabled = false;
            hits.Clear();
            eventSystem.RaycastAll( data, hits );
            if( hits.Count != 0 ) throw new Exception( "Old state unexpectedly accepts empty-space input" );
            lines.Add( "PASS original disabled viewport reproduces missing drag target" );
            image.enabled = true;
            float before = scroll.content.anchoredPosition.y;
            scroll.OnInitializePotentialDrag( data );
            scroll.OnBeginDrag( data );
            data.position += Vector2.up * 400f;
            scroll.OnDrag( data );
            scroll.OnEndDrag( data );
            if( scroll.content.anchoredPosition.y <= before + 100f ) throw new Exception( "Content did not move" );
            scroll.verticalNormalizedPosition = 0f;
            Canvas.ForceUpdateCanvases();
            if( scroll.content.rect.height <= scroll.viewport.rect.height ) throw new Exception( "Content cannot overflow" );
            lines.Add( "PASS drag moves content; normalized bottom reachable; content=" + scroll.content.rect.height + " viewport=" + scroll.viewport.rect.height );
            UnityEngine.Object.DestroyImmediate( canvasObject );
            UnityEngine.Object.DestroyImmediate( eventSystem.gameObject );
            File.WriteAllLines( "QualityResults/shop-scroll.txt", lines );
            EditorApplication.Exit( 0 );
            }
            catch( Exception ex )
            {
                lines.Add( ex.ToString() );
                File.WriteAllLines( "QualityResults/shop-scroll.txt", lines );
                EditorApplication.Exit( 1 );
            }
            };
            int wait = 0;
            EditorApplication.CallbackFunction tick = null;
            tick = () =>
            {
                if( ++wait < 30 ) return;
                EditorApplication.update -= tick;
                verify();
            };
            EditorApplication.update += tick;
        }
        catch( Exception exception )
        {
            lines.Add( exception.ToString() );
            Directory.CreateDirectory( "QualityResults" );
            File.WriteAllLines( "QualityResults/shop-scroll.txt", lines );
            Debug.LogException( exception );
            EditorApplication.Exit( 1 );
        }
    }
}




```
