using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ProjectQualityChecks
{
    static readonly List<string> results = new List<string>();
    static int errors;
    static int componentCount;

    [MenuItem( "Tools/WonheeSea/Validate Town References" )]
    public static void Validate()
    {
        bool success = ValidateReferences();
        if( Application.isBatchMode )
            EditorApplication.Exit( success ? 0 : 1 );
    }

    static bool ValidateReferences()
    {
        results.Clear();
        errors = 0;
        componentCount = 0;
        string[] scenePaths = { "Assets/02 Scenes/LoginScene.unity", "Assets/02 Scenes/TownScene_Stage1.unity" };
        foreach( string path in scenePaths )
        {
            var scene = SceneManager.GetSceneByPath( path );
            bool wasLoaded = scene.IsValid() && scene.isLoaded;
            if( wasLoaded == false )
                scene = EditorSceneManager.OpenScene( path, OpenSceneMode.Additive );

            try
            {
                foreach( var root in scene.GetRootGameObjects() )
                    CheckHierarchy( root, path );
            }
            finally
            {
                if( wasLoaded == false )
                    EditorSceneManager.CloseScene( scene, true );
            }
        }

        string[] folders = { "Assets/05 Prefabs", "Assets/Resources" };
        foreach( string folder in folders )
        {
            if( AssetDatabase.IsValidFolder( folder ) == false )
                continue;

            foreach( string guid in AssetDatabase.FindAssets( "t:Prefab", new[] { folder } ) )
            {
                string path = AssetDatabase.GUIDToAssetPath( guid );
                if( IsExcluded( path ) )
                    continue;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>( path );
                if( prefab == null )
                    Fail( path + ": 프리팹 로드 실패" );
                else
                    CheckHierarchy( prefab, path );
            }
        }

        if( Resources.Load<Font>( "Fonts/LocalizationCJK" ) == null )
            Fail( "Resources/Fonts/LocalizationCJK 폰트 누락" );

        results.Insert( 0, $"Town/Login and non-customer/non-dungeon prefab reference check. Components: {componentCount}, Errors: {errors}" );
        string output = Path.Combine( Directory.GetCurrentDirectory(), "QualityResults" );
        Directory.CreateDirectory( output );
        File.WriteAllLines( Path.Combine( output, "references.txt" ), results );
        Debug.Log( results[ 0 ] );
        return errors == 0;
    }

    static bool IsExcluded( string path )
    {
        return path.IndexOf( "Customer", StringComparison.OrdinalIgnoreCase ) >= 0 || path.IndexOf( "Dungeon", StringComparison.OrdinalIgnoreCase ) >= 0 || path.IndexOf( "/Sea/", StringComparison.OrdinalIgnoreCase ) >= 0 || path.IndexOf( "/Fish/", StringComparison.OrdinalIgnoreCase ) >= 0;
    }

    static void CheckHierarchy( GameObject root, string assetPath )
    {
        foreach( var trans in root.GetComponentsInChildren<Transform>( true ) )
        {
            string hierarchy = trans.name;
            for( var parent = trans.parent; parent != null; parent = parent.parent )
                hierarchy = parent.name + "/" + hierarchy;

            if( IsExcluded( hierarchy ) )
                continue;

            foreach( var component in trans.GetComponents<Component>() )
            {
                componentCount++;
                if( component == null )
                {
                    Fail( assetPath + " / " + hierarchy + ": Missing Component/Script" );
                    continue;
                }

                var serialized = new SerializedObject( component );
                CheckRequiredFields( serialized, component, assetPath + " / " + hierarchy );
                var property = serialized.GetIterator();
                while( property.NextVisible( true ) )
                {
                    if( property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceInstanceIDValue != 0 && property.objectReferenceValue == null )
                        Fail( assetPath + " / " + hierarchy + " / " + component.GetType().Name + "." + property.propertyPath + ": Missing Reference" );
                }
            }
        }
    }

    static void CheckRequiredFields( SerializedObject serialized, Component component, string path )
    {
        string[] required;
        switch( component.GetType().Name )
        {
            case "LoginManager":
                required = new[] { "objAuthGroup", "btAuthGuest" };
                var loadingText = serialized.FindProperty( "txLoading" );
                var loadingTMP = serialized.FindProperty( "txLoad" );
                if( loadingText?.objectReferenceValue == null && loadingTMP?.objectReferenceValue == null )
                    Fail( path + ": 로그인 진행 상황 텍스트 미할당" );

                string nextScene = serialized.FindProperty( "nextSceneName" )?.stringValue;
                bool hasNextScene = false;
                foreach( var scene in EditorBuildSettings.scenes )
                    hasNextScene |= scene.enabled && Path.GetFileNameWithoutExtension( scene.path ) == nextScene;

                if( string.IsNullOrEmpty( nextScene ) || hasNextScene == false )
                    Fail( path + ": 로그인 대상 씬이 빌드 설정에 없습니다. Scene: " + nextScene );
                break;
            case "UIManager":
                required = new[] { "txGold", "imgGold", "txDia", "imgDia", "txEnchant", "imgEnchant", "txLevel", "txRating", "storePopup", "popupBoxSetting", "txQuest" };
                break;
            case "PopupBoxSetting":
                required = new[] { "rectPanel", "font" };
                break;
            case "ShopItemContent":
                required = new[] { "imgIcon", "txName", "txCost", "btBuy" };
                break;
            case "PopupBoxShop":
                required = new[] { "storeScrollView", "itemContent", "itemTransform", "itemInfoPrefab", "txGold", "txDia", "txEnchant" };
                break;
            case "EmployeeSpawner":
                required = new[] { "employeePrefab", "transSpawnPoint", "pathFinding" };
                break;
            default:
                return;
        }

        foreach( string name in required )
        {
            var property = serialized.FindProperty( name );
            if( property == null || property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue == null )
                Fail( path + " / " + component.GetType().Name + "." + name + ": 필수 참조 미할당" );
        }
    }

    static void Fail( string message )
    {
        errors++;
        results.Add( message );
        Debug.LogError( "[Quality] " + message );
    }

    public static void BuildWindows()
    {
        if( ValidateReferences() == false )
        {
            EditorApplication.Exit( 1 );
            return;
        }

        var scenes = new List<string>();
        foreach( var scene in EditorBuildSettings.scenes )
        {
            if( scene.enabled )
                scenes.Add( scene.path );
        }

        var report = BuildPipeline.BuildPlayer( new BuildPlayerOptions()
        {
            scenes = scenes.ToArray(),
            locationPathName = "QualityResults/Windows/WonheesSea.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        } );
        File.WriteAllText( "QualityResults/build.txt", $"Result: {report.summary.result}, Errors: {report.summary.totalErrors}, Warnings: {report.summary.totalWarnings}, Bytes: {report.summary.totalSize}" );
        EditorApplication.Exit( report.summary.result == BuildResult.Succeeded ? 0 : 1 );
    }
}
