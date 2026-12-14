#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using Roost.Net;

// Optional local capture harness. It uses the same client and command as E.
// Keep a normal player running alongside this process for an independent observer.
public sealed class CrossingCapture : MonoBehaviour
{
    string folder;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var path=Environment.GetEnvironmentVariable("ROOST_CAPTURE");
        if(string.IsNullOrEmpty(path))return;
        var link=FindFirstObjectByType<StationClient>();
        link.gameObject.AddComponent<CrossingCapture>().folder=path;
    }

    IEnumerator Start()
    {
        var link=GetComponent<StationClient>();
        var hud=GetComponent<Postmark>();
        float until=Time.realtimeSinceStartup+22;
        while(!link.Ready||link.Lever.Active){
            if(Time.realtimeSinceStartup>until){Application.Quit(2);yield break;}
            yield return null;
        }
        Directory.CreateDirectory(folder);
        yield return new WaitForSecondsRealtime(.55f);
        yield return Shot("opening");
        int trip=link.Lever.Trip;
        link.Pull();
        while(link.Ready&&link.Lever.Trip==trip&&Time.realtimeSinceStartup<until)yield return null;
        if(!link.Ready||link.Lever.Trip==trip){Application.Quit(3);yield break;}
        var audio = link.GetComponentInChildren<DispatchLever>().ratchet;
        float start = Time.realtimeSinceStartup;
        float[] samples = new float[1024];
        float peak = 0;
        while (Time.realtimeSinceStartup - start < 3.04f)
        {
            if (audio.isPlaying)
            {
                audio.GetOutputData(samples, 0);
                foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            yield return null;
        }
        Debug.Log($"Lever audio peak {peak:0.000}");
        yield return Shot("showcase");
        hud.Inside=true;
        hud.SelectPorter=true;
        yield return Shot("inside");
        Debug.Log($"Capture #{link.Lever.Trip} {link.Transport} keeper {link.Self.EntityId} • {link.Swift.PosX} / {link.Porter.PosX}");
        while(link.Ready&&link.Lever.Active&&Time.realtimeSinceStartup<until)yield return null;
        if (!link.Ready || link.Lever.Blocked || link.Lever.Active) { Application.Quit(4); yield break; }
        if (Environment.GetEnvironmentVariable("ROOST_CAPTURE_TROLLEY") == "1")
        {
            hud.Inside = false;
            yield return MoveUntil(link, Vector2.right, () => link.NearTrolley);
            link.HandleTrolley();
            yield return new WaitForSecondsRealtime(.45f);
            if (!link.Holding) { Application.Quit(5); yield break; }
            yield return MoveUntil(link, Vector2.up, () => link.Trolley.PosZ > -2.7f);
            yield return new WaitForSecondsRealtime(.4f);
            yield return Shot("trolley");
            link.HandleTrolley();
            yield return new WaitForSecondsRealtime(.35f);
            if (!link.Ready || link.Holding || link.Trolley.PosZ < -2.7f) { Application.Quit(6); yield break; }
            yield return MoveUntil(link, Vector2.left, () => link.Near);
            link.Pull();
            until = Time.realtimeSinceStartup + 15;
            while (link.Ready && link.Porter.PosZ < 2.45f && Time.realtimeSinceStartup < until) yield return null;
            if (!link.Ready || link.Porter.PosZ < 2.45f) { Application.Quit(7); yield break; }
            yield return Shot("detour");
            while (link.Ready && link.Lever.Active && Time.realtimeSinceStartup < until) yield return null;
        }
        Application.Quit(link.Ready && !link.Lever.Blocked && !link.Lever.Active ? 0 : 8);
    }

    IEnumerator MoveUntil(StationClient link, Vector2 direction, Func<bool> reached)
    {
        float until = Time.realtimeSinceStartup + 3;
        while (link.Ready && !reached() && Time.realtimeSinceStartup < until)
        {
            ClientFactory.SendWalk(link.Client, link.Self.EntityId, direction.x, direction.y);
            yield return new WaitForSecondsRealtime(.095f);
        }
        if (link.Ready) ClientFactory.SendWalk(link.Client, link.Self.EntityId, 0, 0);
        yield return new WaitForSecondsRealtime(.15f);
    }

    IEnumerator Shot(string name)
    {
        yield return new WaitForEndOfFrame();
        var image=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(folder,name+".png"),image.EncodeToPNG());
        Destroy(image);
    }
}
#endif
