using System;
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using KSP;

namespace NearAndFarScience
{
    enum ExperimentSituations
    {
        SrfLanded = 1,
        SrfSplashed = 2,
        FlyingLow = 4,
        FlyingHight = 8,
        InSpaceLow = 16,
        InSpaceHight = 32,
        InRingLowSpeed = 64,
        InRingHighSpeed = 128,
    }

    [KSPAddon(KSPAddon.Startup.Instantly, true)]
    public class HarmonyLoader : MonoBehaviour
    {
        public void Start()
        {
            var harmony = new Harmony("NearAndFarscience");
            harmony.PatchAll();
        }
    }

    [HarmonyPatch(typeof(ModuleScienceExperiment))]
    public static class ScienceExperimentPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(ModuleScienceExperiment.DeployExperiment))]
        public static void DeployExperiment_Postfix(ModuleScienceExperiment __instance)
        {
            __instance.StartCoroutine(OverrideSpaceBiomeRoutine(__instance));
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(ModuleScienceExperiment.DeployAction))]
        public static void DeployAction_Postfix(ModuleScienceExperiment __instance)
        {
            __instance.StartCoroutine(OverrideSpaceBiomeRoutine(__instance));
        }

        private static IEnumerator OverrideSpaceBiomeRoutine(ModuleScienceExperiment instance)
        {
            float timeout = 5f;
            while (instance.GetScienceCount() == 0 && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (instance.GetScienceCount() == 0 || instance.vessel == null)
            {
                yield break;
            }

            global::ExperimentSituations base_situation = ScienceUtil.GetExperimentSituation(instance.vessel);
            ExperimentSituations situation = (ExperimentSituations)base_situation;

            if (NearAndFarSettings.PlanetDatas.TryGetValue(instance.vessel.mainBody.bodyName, out PlanetData planetData))
            {
                if (planetData.ring != null)//planet has ring?
                {
                    if ((48 & (int)base_situation) != 0) //is in space? 16 low + 32 hight
                    {
                        Vector3d vessel_pos = instance.vessel.GetWorldPos3D();
                        Vector3d body_pos = instance.vessel.mainBody.position;
                        double distance = (vessel_pos - body_pos).magnitude;
                        if (planetData.ring.altMin < distance && distance < planetData.ring.altMax)
                        {
                            // Convert from rotating Unity world space to KSP's fixed inertial space
                            Vector3d relative_pos_inertial = QuaternionD.Inverse(Planetarium.fetch.rotation) * (vessel_pos - body_pos);

                            // In KSP's inertial frame (Planetarium.right = LAN 0, Planetarium.up = North)
                            // Rotating around the Ascending Node (which is at angle LAN from Planetarium.right) by -inclination:
                            QuaternionD lanRot = QuaternionD.AngleAxis(-planetData.ring.LAN, Vector3d.up);
                            Vector3d ascendingNode = lanRot * Vector3d.right;
                            Vector3d normal = QuaternionD.AngleAxis(-planetData.ring.inclination, ascendingNode) * Vector3d.up;

                            double above_ring = Vector3d.Dot(normal, relative_pos_inertial);

                            if (Math.Abs(above_ring) <= planetData.ring.thickness / 2)
                            {
                                // acc = GM / r^2
                                // acc = v^2 / r   -->   v = sqrt(acc *r)
                                //v = sqrt(GM / r)
                                double asteroid_velocity =  Math.Sqrt(instance.vessel.mainBody.gravParameter / distance);

                                Vector3d asteroid_velocity_vector = Vector3d.Cross(relative_pos_inertial, normal).normalized * asteroid_velocity;
                                Vector3d vessel_velocity_vector = QuaternionD.Inverse(Planetarium.fetch.rotation) * instance.vessel.obt_velocity;

                                if ((asteroid_velocity_vector - vessel_velocity_vector).magnitude > planetData.ring.HighLowSpeedCutoff)
                                     situation = ExperimentSituations.InRingHighSpeed;
                                else situation = ExperimentSituations.InRingLowSpeed;
                            }
                        }
                    }
                }

                FaceData[] Dichotomys = planetData.faces;
                ModuleScienceExperimentDichotomy DichotomyModule = instance.part.partInfo.partPrefab.FindModuleImplementing<ModuleScienceExperimentDichotomy>();
                string[] ExperimentDichotomy = DichotomyModule.ExperimentDichotomy;

                List<int> validDichotomyIDs0 = new List<int>() { };

                for (int i0 = 0; i0 < Dichotomys.Length; i0++)
                {
                    for (int i1 = 0; i1 < ExperimentDichotomy.Length; i1++)
                    {
                        if (Dichotomys[i0].name == ExperimentDichotomy[i1]) validDichotomyIDs0.Add(i0);
                    }
                }

                List<FaceData> validDichotomys1 = new List<FaceData>() { };

                for (int i = 0; i < validDichotomyIDs0.Count; i++)
                {
                    FaceData Dichotomy = Dichotomys[validDichotomyIDs0[i]];
                    Override[] overrides = Dichotomy.Overrides;
                    for (int o = 0; o < overrides.Length; o++)
                    {
                        if (instance.experimentID == overrides[o].experimentID)
                        {
                            if ((overrides[o].situationMask & (int)situation) != 0)
                            {
                                validDichotomys1.Add(Dichotomy);
                            }
                            goto overridefound;
                        }
                    }
                    if ((Dichotomys[i].situationMask & (int)situation) != 0)
                    {
                        validDichotomys1.Add(Dichotomy);
                    }
                    overridefound:;
                }

                ScienceData[] dataList = instance.GetData();
                for (int j = 0; j < dataList.Length; j++)
                {
                    RewriteScienceData(instance, dataList[j], situation, validDichotomys1.ToArray());
                }
                yield break;
            }
        }

        private static void RewriteScienceData(ModuleScienceExperiment instance, ScienceData data, ExperimentSituations situation, FaceData[] Dichotomys)
        {
            string bodyName = instance.vessel.mainBody.bodyName;

            Vector3d vessel_pos = instance.vessel.GetWorldPos3D();
            Vector3d body_pos = instance.vessel.mainBody.position;
            Vector3d body_parent_pos = instance.vessel.mainBody.referenceBody.position;

            string sidesID = "";
            string sidesDisplay = "";
            for (int i = 0; i < Dichotomys.Length; i++)
            {
                if (Vector3d.Dot(vessel_pos - body_pos, body_parent_pos - body_pos) < 0)
                {
                    sidesID += Dichotomys[i].farID;
                    sidesDisplay += $" {Dichotomys[i].farDisplayName}";
                }
                else
                {
                    sidesID += Dichotomys[i].nearID;
                    sidesDisplay += $" {Dichotomys[i].nearDisplayName}";
                }
            }

            data.subjectID = $"{instance.experimentID}@{bodyName}{situation}{sidesID}";

            if (situation == ExperimentSituations.InRingHighSpeed)
            {
                data.title = data.title.Replace("Space High", "Ring at High Speed");
                data.title = data.title.Replace("space high", "ring at high speed");
                data.title = data.title.Replace("Space Low" , "Ring at High Speed");
                data.title = data.title.Replace("space low" , "ring at high speed");
            }
            else if (situation == ExperimentSituations.InRingLowSpeed)
            {
                data.title = data.title.Replace("Space High", "Ring at Low Speed");
                data.title = data.title.Replace("space high", "ring at low speed");
                data.title = data.title.Replace("Space Low" , "Ring at Low Speed");
                data.title = data.title.Replace("space low" , "ring at low speed");
            }

            ScienceExperiment exp = ResearchAndDevelopment.GetExperiment(instance.experimentID);
            if (exp != null)
            {
                //data.title = $"{exp.experimentTitle} {instance.vessel.mainBody.bodyName} {situation} {side}";
                if (sidesDisplay != "") data.title = $"{data.title}'s{sidesDisplay}";
            }
        }
    }
}
