using UnityEngine;

namespace CaramelContentFramework.Runtime.HotReload;

public sealed class HotReloadBehaviour : MonoBehaviour
{
    private const float PollSeconds = 1f;

    private HotReloader? reloader;
    private float untilNextPoll = PollSeconds;

    public void Begin(HotReloader hotReloader)
    {
        reloader = hotReloader;
    }

    private void Update()
    {
        if (reloader is null)
        {
            return;
        }

        untilNextPoll -= Time.unscaledDeltaTime;
        if (untilNextPoll > 0f)
        {
            return;
        }

        untilNextPoll = PollSeconds;
        reloader.Poll();
    }
}
