using System.Collections;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations.Rigging;

public static class InspectTaskAssignment
{
    public static async Task<string> StartReceptionAndInspectFirstCarry()
    {
        var reception = Object.FindFirstObjectByType<Reception>();
        if (reception == null)
            return "Reception introuvable.";

        var arrival = typeof(Reception).GetMethod(
            "FaireArriver",
            BindingFlags.Instance | BindingFlags.NonPublic);
        if (arrival == null)
            return "La coroutine d'arrivée est introuvable.";

        reception.StartCoroutine((IEnumerator)arrival.Invoke(reception, null));
        var workers = Object.FindObjectsByType<Manutentionnaire>(FindObjectsSortMode.None);
        for (var i = 0; i < 1000; i++)
        {
            foreach (var worker in workers)
            {
                if (!worker.Activite.StartsWith("Je porte un carton"))
                    continue;

                var animator = worker.GetComponent<Animator>();
                var pointField = typeof(Manutentionnaire).GetField(
                    "pointDePortage",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var point = (Transform)pointField.GetValue(worker);
                var rig = worker.transform.Find("RigPortage")?.GetComponent<Rig>();
                return $"worker={worker.name}; activity={worker.Activite}; " +
                       $"DoigtsPortage={worker.GetComponent<DoigtsPortage>() != null}; " +
                       $"DoigtsLayer={animator.GetLayerIndex("Doigts")}; " +
                       $"Porte={animator.GetBool("Porte")}; rigWeight={rig?.weight}; " +
                       $"carryChildren={point.childCount}";
            }
            await Task.Delay(100);
        }

        var output = new StringBuilder("Timeout; ");
        foreach (var worker in workers)
            output.Append($"{worker.name}: {worker.Activite}; ");
        return output.ToString();
    }

    public static string FreezeAndInspectWorkers()
    {
        EditorApplication.isPaused = true;
        var output = new StringBuilder();
        var workers = Object.FindObjectsByType<Manutentionnaire>(FindObjectsSortMode.None);
        foreach (var worker in workers)
        {
            var animator = worker.GetComponent<Animator>();
            var rigField = typeof(Manutentionnaire).GetField(
                "rigPortage",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var pointField = typeof(Manutentionnaire).GetField(
                "pointDePortage",
                BindingFlags.Instance | BindingFlags.NonPublic);
            var rig = (Rig)rigField.GetValue(worker);
            var point = (Transform)pointField.GetValue(worker);
            var builder = worker.GetComponent<RigBuilder>();
            output.AppendLine(
                $"{worker.name}; activity={worker.Activite}; porte={animator.GetBool("Porte")}; " +
                $"Doigts={animator.GetLayerIndex("Doigts")}; fingerScript={worker.GetComponent<DoigtsPortage>() != null}; " +
                $"assignedRig={rig?.name}:{rig?.weight:F2}; childRigs={builder.layers.Count}; " +
                $"carryChildren={point.childCount}");
            foreach (var childRig in worker.GetComponentsInChildren<Rig>(true))
                output.AppendLine($"  childRig={childRig.name}; weight={childRig.weight:F2}; active={childRig.gameObject.activeInHierarchy}");
            foreach (var constraint in worker.GetComponentsInChildren<TwoBoneIKConstraint>(true))
                output.AppendLine($"  IK={constraint.name}; weight={constraint.weight:F2}; target={constraint.data.target}");
        }
        return output.ToString();
    }

    public static async Task<string> WaitForOtherWorkerCarry()
    {
        var workers = Object.FindObjectsByType<Manutentionnaire>(FindObjectsSortMode.None);
        EditorApplication.isPaused = false;
        for (var i = 0; i < 1000; i++)
        {
            foreach (var worker in workers)
            {
                if (worker.name == "Operateur_Guidage")
                    continue;

                var animator = worker.GetComponent<Animator>();
                if (animator.GetBool("Porte"))
                {
                    await Task.Delay(200);
                    EditorApplication.isPaused = true;
                    var fingerScript = worker.GetComponent<DoigtsPortage>();
                    return $"worker={worker.name}; activity={worker.Activite}; " +
                           $"DoigtsPortage={fingerScript != null && fingerScript.enabled}; " +
                           $"DoigtsWeight={animator.GetLayerWeight(animator.GetLayerIndex("Doigts")):F2}; " +
                           $"RigWeight={worker.GetComponentInChildren<Rig>().weight:F2}";
                }
            }
            await Task.Delay(100);
        }

        EditorApplication.isPaused = true;
        return "Aucun autre opérateur n'est entré en portage.";
    }

    public static async Task<string> WaitForOtherRigStable()
    {
        var worker = FindActiveOtherWorker();
        if (worker == null)
            return "Aucun autre opérateur ne porte actuellement de carton.";

        var animator = worker.GetComponent<Animator>();
        var fingerScript = worker.GetComponent<DoigtsPortage>();
        var rebuiltField = typeof(DoigtsPortage).GetField(
            "rigReconstruitPourCarton",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var portageLayer = animator.GetLayerIndex("Portage");
        EditorApplication.isPaused = false;

        for (var i = 0; i < 100; i++)
        {
            var state = animator.GetCurrentAnimatorStateInfo(portageLayer);
            var rebuilt = (bool)rebuiltField.GetValue(fingerScript);
            if (animator.GetBool("Porte") && state.IsName("Porter")
                && !animator.IsInTransition(portageLayer) && rebuilt)
            {
                await Task.Delay(200);
                EditorApplication.isPaused = true;
                return $"{worker.name}; rig stable={rebuilt}; DoigtsWeight=" +
                       $"{animator.GetLayerWeight(animator.GetLayerIndex("Doigts")):F2}";
            }
            await Task.Delay(100);
        }

        EditorApplication.isPaused = true;
        return $"{worker.name}; timed out waiting for the stable Porter state.";
    }

    public static string FrameOtherWorkerSide()
    {
        var worker = FindActiveOtherWorker();
        if (worker == null)
            return "Aucun autre opérateur ne porte actuellement de carton.";

        var pointField = typeof(Manutentionnaire).GetField(
            "pointDePortage",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var point = (Transform)pointField.GetValue(worker);
        var box = FindBox(point);
        if (box == null)
            return $"{worker.name}: carton introuvable au point de portage.";

        var target = GetBounds(box).center;
        return SetReviewCamera(target + worker.transform.right * 0.9f + Vector3.up * 0.2f, target);
    }

    public static string FrameOtherWorkerFront()
    {
        var worker = FindActiveOtherWorker();
        if (worker == null)
            return "Aucun autre opérateur ne porte actuellement de carton.";

        var pointField = typeof(Manutentionnaire).GetField(
            "pointDePortage",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var point = (Transform)pointField.GetValue(worker);
        var box = FindBox(point);
        if (box == null)
            return $"{worker.name}: carton introuvable au point de portage.";

        var target = GetBounds(box).center;
        return SetReviewCamera(target + worker.transform.forward * 1.2f + Vector3.up * 0.25f, target);
    }

    public static string InspectOtherWorkerGeometry()
    {
        var worker = FindActiveOtherWorker();
        if (worker == null)
            return "Aucun autre opérateur ne porte actuellement de carton.";

        var animator = worker.GetComponent<Animator>();
        var pointField = typeof(Manutentionnaire).GetField(
            "pointDePortage",
            BindingFlags.Instance | BindingFlags.NonPublic);
        var point = (Transform)pointField.GetValue(worker);
        var box = FindBox(point);
        var bounds = GetBounds(box);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        var right = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var leftThumb = animator.GetBoneTransform(HumanBodyBones.LeftThumbDistal);
        var rightThumb = animator.GetBoneTransform(HumanBodyBones.RightThumbDistal);
        var leftIndex = animator.GetBoneTransform(HumanBodyBones.LeftIndexDistal);
        var rightIndex = animator.GetBoneTransform(HumanBodyBones.RightIndexDistal);
        var leftTarget = point.Find("LeftHandTarget");
        var rightTarget = point.Find("RightHandTarget");

        return $"{worker.name}; isHuman={animator.isHuman}; pointPath={GetPath(point)}; " +
               $"boxWorldBounds={bounds}; boxLocalCenter={point.InverseTransformPoint(bounds.center)}; " +
               $"leftTarget={leftTarget.localPosition}/{leftTarget.position}; leftHand={left.position}; " +
               $"leftThumb={leftThumb.position}; leftIndex={leftIndex.position}; " +
               $"rightTarget={rightTarget.localPosition}/{rightTarget.position}; rightHand={right.position}; " +
               $"rightThumb={rightThumb.position}; rightIndex={rightIndex.position}; " +
               $"rendererCount={box.GetComponentsInChildren<Renderer>(true).Length}";
    }

    static Manutentionnaire FindActiveOtherWorker()
    {
        foreach (var worker in Object.FindObjectsByType<Manutentionnaire>(FindObjectsSortMode.None))
        {
            var animator = worker.GetComponent<Animator>();
            if (worker.name != "Operateur_Guidage" && animator.GetBool("Porte"))
                return worker;
        }
        return null;
    }

    static Transform FindBox(Transform point)
    {
        foreach (Transform child in point)
        {
            if (child.name == "LeftHandTarget" || child.name == "RightHandTarget")
                continue;
            if (child.GetComponentInChildren<Renderer>(true) != null)
                return child;
        }
        return null;
    }

    static Bounds GetBounds(Transform root)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        var bounds = renderers[0].bounds;
        for (var i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static string GetPath(Transform transform)
    {
        var path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }

    static string SetReviewCamera(Vector3 position, Vector3 target)
    {
        var cameraObject = GameObject.Find("FingerReviewCamera");
        if (cameraObject == null)
            cameraObject = new GameObject("FingerReviewCamera");

        var camera = cameraObject.GetComponent<Camera>();
        if (camera == null)
            camera = cameraObject.AddComponent<Camera>();

        camera.enabled = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.35f, 0.35f, 0.35f);
        camera.nearClipPlane = 0.02f;
        camera.farClipPlane = 100f;
        camera.fieldOfView = 45f;
        cameraObject.transform.SetPositionAndRotation(
            position,
            Quaternion.LookRotation(target - position, Vector3.up));
        return $"camera={position}; target={target}";
    }
}
