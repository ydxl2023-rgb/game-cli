using System;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Video;

/// <summary>Independent read-only evidence for the original paid recruitment decoder.</summary>
public static class ChapterTwoVideoObserver
{
    /// <summary>Records live decoder state, VM visibility and managed event subscribers.</summary>
    /// <returns>Detached diagnostics without seeking, skipping or invoking any completion.</returns>
    public static string Snapshot()
    {
        var view = UnityEngine.Object.FindObjectOfType<UIRecruit>();
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var movie = view ? (VideoPlayer)typeof(UIRecruit).GetField("movie", flags).GetValue(view) : null;

        return JsonConvert.SerializeObject(new {
            atUtc = DateTime.UtcNow.ToString("O"),
            Application.isFocused,
            Time.timeScale,
            view = view ? new {
                instance = view.GetInstanceID(),
                view.vm.MovieVisible,
                view.vm.DialogueVisible,
                view.vm.RetryVisible,
                view.vm.Dialogue
            } : null,
            decoder = movie ? new {
                instance = movie.GetInstanceID(),
                movie.isPrepared,
                movie.isPlaying,
                movie.isPaused,
                movie.frame,
                movie.time,
                movie.length,
                movie.frameCount,
                clip = movie.clip ? movie.clip.name : null,
                callbacks = new[] { "prepareCompleted", "loopPointReached", "errorReceived" }
                    .Select(name => DescribeCallback(movie, name))
            } : null
        });
    }

    /// <summary>Reads managed subscriptions without raising an event.</summary>
    /// <param name="movie">Actual original decoder.</param>
    /// <param name="name">Managed event name.</param>
    /// <returns>Observable subscriber methods, or null when the runtime exposes no field.</returns>
    private static object DescribeCallback(VideoPlayer movie, string name)
    {
        var field = typeof(VideoPlayer).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
        var callback = field == null ? null : field.GetValue(movie) as Delegate;

        return new {
            name,
            fieldObservable = field != null,
            subscribers = callback?.GetInvocationList().Select(handler => new {
                owner = handler.Target?.GetType().FullName,
                method = handler.Method.Name
            })
        };
    }
}
