// IN309 full run: Week 13 slide check (NPC, Welcome panel, dialogue), then the Week 11 puzzle self-test (key, lever, door, sounds).
// Started from menu IN309 > Run Full Test.
using System.Collections;
using UnityEngine;

public class FullRunTest : MonoBehaviour
{
    IEnumerator Start()
    {
        Debug.Log("IN309 FULL RUN: part 1/2 - Week 13 UI, dialogue and NPC");
        var w13 = gameObject.AddComponent<Week13SlideCheck>();
        yield return new WaitUntil(() => w13.done);
        yield return new WaitForSeconds(2f);


        Debug.Log("IN309 FULL RUN: part 2/2 - Week 11 key, lever and door");
        var w11 = gameObject.AddComponent<Week11SelfTest>();
        yield return new WaitUntil(() => w11.done);

        if (w13.failed + w11.failed == 0) Debug.Log("IN309 FULL RUN RESULT: EVERYTHING PASSED");
        else Debug.LogError("IN309 FULL RUN RESULT: " + (w13.failed + w11.failed) + " CHECK(S) FAILED");
    }
}
