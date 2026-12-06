//using System;
//using System.Collections;
//using System.Collections.Generic;
//using System.Linq;
//using System.Text;
//using System.Threading.Tasks;
//using UnityEngine;
//using KSP;

//namespace FarAndNearScience
//{
//    public class ModuleFarAndNearScienceExperiment : ModuleScienceExperiment, IScienceDataContainer
//    {
//        new public void DeployExperiment()
//        {
//            base.DeployExperiment();
//            StartCoroutine(OverrideSpaceBiomeRoutine());
//        }

//        new public void DeployAction(KSPActionParam actParams)
//        {
//            base.DeployAction(actParams);
//            StartCoroutine(OverrideSpaceBiomeRoutine());
//        }

//        private IEnumerator OverrideSpaceBiomeRoutine()
//        {
//            // Wait until the stock DataGather generates the Science
//            while (GetScienceCount() == 0)
//            {
//                yield return null;
//            }

//            ExperimentSituations situation = ScienceUtil.GetExperimentSituation(vessel);
//            if (situation == ExperimentSituations.InSpaceLow
//             || situation == ExperimentSituations.InSpaceHigh)
//            {
//                ScienceData[] dataList = GetData();
//                for (int i = 0; i < dataList.Length; i++)
//                {
//                    RewriteScienceData(dataList[i], situation);
//                }
//            }
//        }

//        private void RewriteScienceData(ScienceData data, ExperimentSituations situation)
//        {
//            string bodyName = vessel.mainBody.bodyName;

//            Vector3d vessel_pos = vessel.GetWorldPos3D();
//            Vector3d body_pos = vessel.mainBody.position;
//            Vector3d body_parent_pos = vessel.mainBody.referenceBody.position;
//            if (Vector3d.Dot(vessel_pos - body_pos, body_parent_pos - body_pos) < 0)
//            {
//                string basePrefix = $"{experimentID}@{bodyName}{situation}Farside";

//                data.subjectID = basePrefix;

//                ScienceExperiment exp = ResearchAndDevelopment.GetExperiment(experimentID);
//                if (exp != null)
//                {
//                    data.title = $"{exp.experimentTitle}{situation}Farside";
//                }
//            }
//            else
//            {
//                string basePrefix = $"{experimentID}@{bodyName}{situation}Nearside";

//                data.subjectID = basePrefix;

//                ScienceExperiment exp = ResearchAndDevelopment.GetExperiment(experimentID);
//                if (exp != null)
//                {
//                    data.title = $"{exp.experimentTitle}{situation}Nearside";
//                }
//            }

//        }
//    }
//}
