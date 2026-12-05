# RevalidationAuth.cs

원본 파일 `Docs/QualityChecks/CommitRevalidation/RevalidationAuth.cs.txt`

원본 SHA256 `F8198EC5D999305482E31F8E41F5491DE1A70D11862A905E4871A165A93C59FF`

```csharp
using System;
using System.Reflection;
using BackEnd;

public static class RevalidationAuth
{
    public static void Login()
    {
        string id = Environment.GetEnvironmentVariable( "WONHEE_RECHECK_ID" );
        string password = Environment.GetEnvironmentVariable( "WONHEE_RECHECK_PASSWORD" );
        if( string.IsNullOrEmpty( id ) || !id.StartsWith( "qaprev" ) || string.IsNullOrEmpty( password ) )
            throw new Exception( "Dedicated revalidation credentials required" );
        var auth = Backend.BMember.CustomLogin( id, password );
        if( auth == null || !auth.IsSuccess() )
        {
            var signup = Backend.BMember.CustomSignUp( id, password, "Commit revalidation" );
            if( signup == null || ( !signup.IsSuccess() && signup.GetStatusCode() != "409" ) )
                throw new Exception( "Dedicated QA signup failed" );
            auth = Backend.BMember.CustomLogin( id, password );
        }
        if( auth == null || !auth.IsSuccess() )
            throw new Exception( "Dedicated QA authentication failed" );
        typeof( BackendManager ).GetMethod( "LoginGetUserInfo", BindingFlags.NonPublic | BindingFlags.Instance ).Invoke( BackendManager.Ins, null );
    }
}

```
