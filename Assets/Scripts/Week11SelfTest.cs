// IN309 Week 11 self-test. Started from menu IN309 > Run Week 11 Self-Test.
// Walks the Week 11 checklist in Play mode and prints PASS/FAIL lines to the Console.
using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

public class Week11SelfTest : MonoBehaviour
{
    int pass, fail;
    public bool done;
    public int failed => fail;

    void Check(bool ok, string what)
    {
        if (ok) { pass++; Debug.Log("IN309 PASS: " + what); }
        else { fail++; Debug.LogError("IN309 FAIL: " + what); }
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(1.5f);

        var leverGo = GameObject.Find("Lever");
        var leverGrab = leverGo.GetComponent<XRGrabInteractable>();
        var hinge = leverGo.GetComponent<HingeJoint>();
        var trig = leverGo.GetComponent<LeverDoorTrigger>();
        var leverAudio = leverGo.GetComponent<AudioSource>();
        var doorHinge = trig.doorTransform;
        var doorAudio = doorHinge.GetComponent<AudioSource>();
        var socket = FindObjectOfType<XRSocketInteractor>();
        var keyGo = GameObject.Find("Key");
        var key = keyGo.GetComponent<XRGrabInteractable>();

        Check(trig.leverHinge && trig.doorTransform && trig.doorOpenClip && trig.doorCloseClip && trig.leverAudioSource,
              "LeverDoorTrigger fields are all filled");
        Check(!leverGrab.enabled, "Lever cannot be grabbed before the key is in the socket");

        // Put the key into the socket
        var krb = keyGo.GetComponent<Rigidbody>();
        krb.velocity = Vector3.zero;
        keyGo.transform.position = socket.transform.position;
        krb.position = socket.transform.position;
        yield return new WaitForSeconds(1.0f);
        Check(socket.hasSelection, "Key snaps into the socket");
        Check(leverGrab.enabled, "Lever becomes grabbable after the key is inserted");

        Quaternion closedRot = doorHinge.localRotation;

        // Pull lever down with the hinge motor
        yield return Drive(hinge, -120f, 1.0f);
        Check(hinge.angle < trig.openTriggerAngle, "Lever pulls down (angle " + hinge.angle.ToString("F1") + ")");
        Check(Quaternion.Angle(doorHinge.localRotation, closedRot) > 90f, "Door opens on first pull");
        Check(doorAudio.clip == trig.doorOpenClip, "door_open sound played");
        Check(leverAudio.isPlaying, "Lever sound plays while lever is down");

        // Hold down: must not toggle again
        yield return new WaitForSeconds(1.0f);
        Check(Quaternion.Angle(doorHinge.localRotation, closedRot) > 90f, "Holding the lever down does not toggle the door again");

        // Release back up, then pull again
        yield return Drive(hinge, 120f, 1.0f);
        Check(hinge.angle > trig.resetAngle, "Lever returns up (angle " + hinge.angle.ToString("F1") + ")");
        Check(!leverAudio.isPlaying, "Lever sound stops when lever is up");
        yield return Drive(hinge, -120f, 1.0f);
        Check(Quaternion.Angle(doorHinge.localRotation, closedRot) < 1f, "Door closes on second pull");
        Check(doorAudio.clip == trig.doorCloseClip, "door_close sound played");
        yield return Drive(hinge, 120f, 1.0f);
        hinge.useMotor = false;

        // Take the key out
        socket.socketActive = false;   // releases the key, like pulling it out
        yield return new WaitForSeconds(0.5f);
        Check(!socket.hasSelection, "Key is released from the socket");
        Check(!leverGrab.enabled, "Lever locks again after the key is taken out");
        socket.socketActive = true;

        if (fail == 0) Debug.Log("IN309 SELFTEST RESULT: ALL " + pass + " CHECKS PASSED");
        else Debug.LogError("IN309 SELFTEST RESULT: " + fail + " FAILED, " + pass + " passed");
        done = true;
    }

    IEnumerator Drive(HingeJoint hj, float velocity, float seconds)
    {
        hj.useMotor = true;
        hj.motor = new JointMotor { targetVelocity = velocity, force = 200f, freeSpin = false };
        yield return new WaitForSeconds(seconds);
    }
}
