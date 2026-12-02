# TownSceneReferenceCheck.cs

원본 파일 `Docs/QualityChecks/TownSceneReferenceCheck.cs.txt`

원본 SHA256 `057D6E2A4295F413B86B657C18186233F38CEF6F57A9CE5CB58992E24A5E6D20`

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class TownSceneReferenceCheck
{
    public static void Run()
    {
        var results = new List<string>();
        int errors = 0;
        foreach( string scenePath in new[] { "Assets/02 Scenes/LoginScene.unity", "Assets/02 Scenes/TownScene_Stage1.unity" } )
        {
            if( File.Exists( scenePath ) == false )
            {
                results.Add( "FAIL Scene path missing: " + scenePath );
                errors++;
                continue;
            }
            var scene = EditorSceneManager.OpenScene( scenePath );
            int components = 0;
            foreach( var root in scene.GetRootGameObjects() )
            {
                foreach( var component in root.GetComponentsInChildren<Component>( true ) )
                {
                    if( component == null )
                    {
                        results.Add( "FAIL Missing script in scene " + scenePath );
                        errors++;
                        continue;
                    }
                    components++;
                    var serialized = new SerializedObject( component );
                    var property = serialized.GetIterator();
                    while( property.NextVisible( true ) )
                    {
                        if( property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue != null || property.objectReferenceInstanceIDValue == 0 )
                            continue;
                        results.Add( "FAIL Missing object " + scenePath + " / " + component.gameObject.name + " / " + component.GetType().Name + " / " + property.propertyPath );
                        errors++;
                    }
                }
            }
            results.Add( "CHECKED " + scenePath + " components=" + components );
        }
        results.Add( "Missing reference errors=" + errors );
        results.Add( "Unassigned optional/required fields with instance ID zero require a separate semantic check." );
        Directory.CreateDirectory( "QualityResults/TownProduction" );
        File.WriteAllLines( "QualityResults/TownProduction/references.txt", results );
        EditorApplication.Exit( errors == 0 ? 0 : 1 );
    }
}

```
