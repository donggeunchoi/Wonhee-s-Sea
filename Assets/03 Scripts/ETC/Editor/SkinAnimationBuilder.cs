using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SkinAnimationBuilder
{
    const string ROOT = "Assets/Resources/SkinAnimations";
    const string CLIP_ROOT = "Assets/04 Animations/Characters/Player/";
    static readonly string[] frameNames = { "Idle_01", "Idle_02", "Down_01", "Down_02", "Up_01", "Up_02", "Side_01", "Side_02" };
    static readonly string[] clipNames = { "Player_T_Town_Idle", "Player_T_Town_Move_Down", "Player_T_Town_Move_Up", "Player_T_Town_Move_Side" };

    [MenuItem( "Tools/WonheeSea/Build Town Skin Animations" )]
    public static void Build()
    {
        var baseController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>( CLIP_ROOT + "Player_T.controller" );
        if( baseController == null )
            throw new Exception( "Player_T.controller가 없습니다." );

        var spriteBinding = EditorCurveBinding.PPtrCurve( "", typeof( SpriteRenderer ), "m_Sprite" );
        var idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>( CLIP_ROOT + clipNames[ 0 ] + ".anim" );
        var idleKeys = idleClip != null ? AnimationUtility.GetObjectReferenceCurve( idleClip, spriteBinding ) : null;
        var referenceSprite = idleKeys != null && idleKeys.Length > 0 ? idleKeys[ 0 ].value as Sprite : null;
        if( referenceSprite == null )
            throw new Exception( "기본 마을 대기 스프라이트가 없습니다." );

        var referenceTexture = ReadTexture( AssetDatabase.GetAssetPath( referenceSprite.texture ) );
        float groundOffset;
        try
        {
            groundOffset = ( GetFootY( referenceTexture.GetPixels32(), referenceTexture.width, referenceSprite.rect ) - referenceSprite.pivot.y ) / referenceSprite.pixelsPerUnit;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate( referenceTexture );
        }

        for( int skinID = 80002; skinID <= 80020; skinID++ )
        {
            string path = string.Format( "{0}/SK_{1}_Town.png", ROOT, skinID );
            var importer = AssetImporter.GetAtPath( path ) as TextureImporter;
            if( importer == null )
                throw new Exception( "스킨 아틀라스가 없습니다. " + path );

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 2048;
            importer.spritePixelsPerUnit = 128;
            importer.GetSourceTextureWidthAndHeight( out int width, out int height );
            var atlas = ReadTexture( path );
            var pixels = atlas.GetPixels32();
            UnityEngine.Object.DestroyImmediate( atlas );
            var slices = new SpriteMetaData[ 8 ];
            for( int i = 0; i < slices.Length; i++ )
            {
                int column = i % 4;
                int row = i / 4;
                int left = Mathf.RoundToInt( column * width / 4f );
                int right = Mathf.RoundToInt( ( column + 1 ) * width / 4f );
                int top = Mathf.RoundToInt( row * height / 2f );
                int bottom = Mathf.RoundToInt( ( row + 1 ) * height / 2f );
                var rect = new Rect( left, height - bottom, right - left, bottom - top );
                float pivotY = ( GetFootY( pixels, width, rect ) - groundOffset * importer.spritePixelsPerUnit ) / rect.height;
                slices[ i ] = new SpriteMetaData() { name = frameNames[ i ], rect = rect, alignment = ( int ) SpriteAlignment.Custom, pivot = new Vector2( 0.5f, pivotY ) };
            }

            importer.spritesheet = slices;
            importer.SaveAndReimport();
            var sprites = new Dictionary<string, Sprite>();
            foreach( var asset in AssetDatabase.LoadAllAssetsAtPath( path ) )
            {
                if( asset is Sprite sprite )
                    sprites.Add( sprite.name, sprite );
            }

            var controller = new AnimatorOverrideController( baseController );
            controller.name = string.Format( "SK_{0}_Town", skinID );
            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            for( int i = 0; i < clipNames.Length; i++ )
            {
                var original = AssetDatabase.LoadAssetAtPath<AnimationClip>( CLIP_ROOT + clipNames[ i ] + ".anim" );
                if( original == null || sprites.TryGetValue( frameNames[ i * 2 ], out Sprite first ) == false || sprites.TryGetValue( frameNames[ i * 2 + 1 ], out Sprite second ) == false )
                    throw new Exception( "스킨 프레임 또는 원본 클립 누락. SkinID: " + skinID );

                string clipPath = string.Format( "{0}/SK_{1}_{2}.anim", ROOT, skinID, clipNames[ i ] );
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>( clipPath );
                if( clip == null )
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset( clip, clipPath );
                }

                EditorUtility.CopySerialized( original, clip );
                clip.name = string.Format( "SK_{0}_{1}", skinID, clipNames[ i ] );
                var binding = EditorCurveBinding.PPtrCurve( "", typeof( SpriteRenderer ), "m_Sprite" );
                var keys = AnimationUtility.GetObjectReferenceCurve( original, binding );
                for( int key = 0; key < keys.Length; key++ )
                    keys[ key ].value = key % 2 == 0 ? first : second;
                AnimationUtility.SetObjectReferenceCurve( clip, binding, keys );
                EditorUtility.SetDirty( clip );
                overrides.Add( new KeyValuePair<AnimationClip, AnimationClip>( original, clip ) );
            }

            controller.ApplyOverrides( overrides );
            string controllerPath = string.Format( "{0}/SK_{1}_Town.overrideController", ROOT, skinID );
            var existing = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>( controllerPath );
            if( existing == null )
                AssetDatabase.CreateAsset( controller, controllerPath );
            else
            {
                EditorUtility.CopySerialized( controller, existing );
                UnityEngine.Object.DestroyImmediate( controller );
                EditorUtility.SetDirty( existing );
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log( "마을 스킨 19종, 152프레임, 76클립 생성 완료." );
    }

    static Texture2D ReadTexture( string path )
    {
        var texture = new Texture2D( 2, 2, TextureFormat.RGBA32, false );
        if( texture.LoadImage( File.ReadAllBytes( path ) ) == false )
        {
            UnityEngine.Object.DestroyImmediate( texture );
            throw new Exception( "스킨 이미지 읽기 실패. Path: " + path );
        }

        return texture;
    }

    static int GetFootY( Color32[] pixels, int textureWidth, Rect rect )
    {
        int minPixels = Mathf.Max( 4, Mathf.CeilToInt( rect.width * 0.02f ) );
        for( int y = 0; y < ( int ) rect.height; y++ )
        {
            int solidPixels = 0;
            int row = ( ( int ) rect.y + y ) * textureWidth + ( int ) rect.x;
            for( int x = 0; x < ( int ) rect.width; x++ )
            {
                if( pixels[ row + x ].a >= 192 )
                    solidPixels++;
            }

            if( solidPixels >= minPixels )
                return y;
        }

        throw new Exception( "스킨 프레임의 발 경계를 찾지 못했습니다. Rect: " + rect );
    }
}
