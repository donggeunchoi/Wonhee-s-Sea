# SkinGroundChecks.cs

원본 파일 `Docs/QualityChecks/SkinGroundChecks.cs.txt`

원본 SHA256 `C57CD138BED5CB62D8BE0493AE1A5CA138EC7F9164FAECE5027A04A694450FD6`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SkinGroundChecks
{
    static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

    public static void BuildAndRun()
    {
        SkinAnimationBuilder.Build();
        Run();
    }

    public static void Run()
    {
        Directory.CreateDirectory( "QualityResults" );
        string log = "QualityResults/skin-ground.txt";
        File.WriteAllText( log, "Ground alignment against original skin visible foot boundary; tolerance 0.025 local units\n" );
        try
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>( "Assets/04 Animations/Characters/Player/Player_T_Town_Idle.anim" );
            var binding = EditorCurveBinding.PPtrCurve( "", typeof( SpriteRenderer ), "m_Sprite" );
            var original = ( Sprite ) AnimationUtility.GetObjectReferenceCurve( clip, binding )[ 0 ].value;
            float ground = GetFootOffset( original );
            int count = 0;
            float maxError = 0;
            for( int skinID = 80002; skinID <= 80020; skinID++ )
            {
                int frames = 0;
                foreach( var asset in AssetDatabase.LoadAllAssetsAtPath( "Assets/Resources/SkinAnimations/SK_" + skinID + "_Town.png" ) )
                {
                    if( !( asset is Sprite sprite ) ) continue;
                    float foot = GetFootOffset( sprite );
                    float error = Mathf.Abs( foot - ground );
                    if( error > 0.025f ) throw new Exception( "Ground mismatch " + skinID + " " + sprite.name + " error=" + error );
                    float oldFoot = foot + ( sprite.pivot.y - sprite.rect.height * 0.1f ) / sprite.pixelsPerUnit;
                    maxError = Mathf.Max( maxError, error );
                    File.AppendAllText( log, string.Format( "PASS Skin:{0} Frame:{1} Reference:{2:F6} Before:{3:F6} After:{4:F6} Error:{5:F6}\n", skinID, sprite.name, ground, oldFoot, foot, error ) );
                    frames++;
                    count++;
                }
                if( frames != 8 ) throw new Exception( "Expected 8 frames: " + skinID );
            }
            if( count != 152 ) throw new Exception( "Expected 152 frames" );
            File.AppendAllText( log, "PASS Total frames: " + count + "; maximum foot error: " + maxError + "; original ground: " + ground + "\n" );
        }
        catch( Exception e )
        {
            File.AppendAllText( log, "FAIL " + e + "\n" );
            EditorApplication.Exit( 1 );
            return;
        }
        finally
        {
            foreach( var texture in textures.Values ) UnityEngine.Object.DestroyImmediate( texture );
            textures.Clear();
        }
        SkinAnimationChecks.Run();
    }

    static float GetFootOffset( Sprite sprite )
    {
        string path = AssetDatabase.GetAssetPath( sprite.texture );
        if( textures.TryGetValue( path, out Texture2D texture ) == false )
        {
            texture = new Texture2D( 2, 2, TextureFormat.RGBA32, false );
            if( !texture.LoadImage( File.ReadAllBytes( path ) ) ) throw new Exception( "Image read failed " + path );
            textures.Add( path, texture );
        }
        Color32[] pixels = texture.GetPixels32();
        Rect rect = sprite.rect;
        for( int y = 0; y < ( int ) rect.height; y++ )
        {
            int count = 0;
            for( int x = 0; x < ( int ) rect.width; x++ )
            {
                if( pixels[ ( ( int ) rect.y + y ) * texture.width + ( int ) rect.x + x ].a >= 192 ) count++;
            }
            if( count >= 4 ) return ( y - sprite.pivot.y ) / sprite.pixelsPerUnit;
        }
        throw new Exception( "No visible foot " + path + "/" + sprite.name );
    }
}

```
