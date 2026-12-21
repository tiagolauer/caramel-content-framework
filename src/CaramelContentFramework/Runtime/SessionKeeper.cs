using CaramelContentFramework.Core.Results;
using UnityEngine;

namespace CaramelContentFramework.Runtime;

public static class SessionKeeper
{
    public static Result KeepAlive(GameObject pluginObject)
    {
        if (pluginObject == null)
        {
            return Result.Fail("the BepInEx manager object is missing");
        }

        var root = pluginObject.transform.root.gameObject;
        if (root.GetComponent<KeepAcrossSessions>() == null)
        {
            root.AddComponent<KeepAcrossSessions>();
        }

        return Result.Ok();
    }
}
