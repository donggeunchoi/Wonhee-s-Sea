# BgmImportCheck.cs

원본 파일 `Docs/QualityChecks/BgmImportCheck.cs.txt`

원본 SHA256 `92DAFA63A03616A6C19B07A64112E2695EEC16AFA55A6ED03CD27964201DDF3A`

```csharp
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class BgmImportCheck
{
    public static void Run()
    {
        const string path = "Assets/07 Sound/WonheesSea_HarborKitchen.mp3";
        try
        {
            AssetDatabase.ImportAsset( path, ImportAssetOptions.ForceSynchronousImport );
            var importer = AssetImporter.GetAtPath( path ) as AudioImporter;
            if( importer == null )
                throw new Exception( "AudioImporter missing: " + path );

            importer.forceToMono = false;
            importer.loadInBackground = true;
            var settings = importer.defaultSampleSettings;
            settings.preloadAudioData = false;
            settings.loadType = AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.8f;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();

            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>( path );
            if( clip == null || clip.length <= 30 || clip.channels <= 0 || clip.frequency <= 0 )
                throw new Exception( "Invalid audio clip: " + path );

            Directory.CreateDirectory( "QualityResults" );
            File.WriteAllText( "QualityResults/bgm-import.txt", $"PASS Unity AudioClip import\nPath: {path}\nDuration: {clip.length:F3}s\nChannels: {clip.channels}\nFrequency: {clip.frequency}\nSamples: {clip.samples}\nLoad type: {clip.loadType}\nBackground: {clip.loadInBackground}\nPreload: {clip.preloadAudioData}\nRuntime playback/listening: not performed\n" );
            EditorApplication.Exit( 0 );
        }
        catch( Exception exception )
        {
            Debug.LogException( exception );
            EditorApplication.Exit( 1 );
        }
    }
}

```
