using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace NearAndFarScience
{
    public class PlanetData
    {
        public Ring ring = null;
        public FaceData[] faces;
    }
    public class Ring
    {
        public float inclination = 0;
        public float LAN = 0;
        public float altMin = 0;
        public float altMax = 0;
        public float thickness = 0;
        public float HighLowSpeedCutoff = 0;
    }
    public class FaceData
    {
        public string name = "";
        public int situationMask = 0;
        public string reference = "";
        public string nearID = "";
        public string farID = "";
        public string nearDisplayName = "";
        public string farDisplayName = "";
        public Override[] Overrides;
    }
    public class Override
    {
        public string experimentID = "";
        public int situationMask = 0;

    }

    [KSPAddon(KSPAddon.Startup.MainMenu, true)]
    public class NearAndFarSettings : MonoBehaviour
    {
        public static Dictionary<string, PlanetData> PlanetDatas { get; private set; } = new Dictionary<string, PlanetData>();

        private static bool isLoaded = false;

        public void Awake()
        {
            if (isLoaded) return;

            ConfigNode[] modNodes = GameDatabase.Instance.GetConfigNodes("NearAndFarScience");
            if (modNodes == null) return;

            foreach (ConfigNode modNode in modNodes)
            {
                foreach (ConfigNode bodyNode in modNode.GetNodes("Body"))
                {
                    string bodyName = null;
                    if (!bodyNode.TryGetValue("name", ref bodyName))
                        continue;

                    PlanetData planetData = new PlanetData();

                    ConfigNode[] DichotomyNodes = bodyNode.GetNodes("Dichotomy");
                    List<FaceData> parsedDichotomys = new List<FaceData>(DichotomyNodes.Length);

                    foreach (ConfigNode DichotomyNode in DichotomyNodes)
                    {
                        FaceData Dichotomy = new FaceData();
                        DichotomyNode.TryGetValue("name", ref Dichotomy.name);
                        DichotomyNode.TryGetValue("situationMask", ref Dichotomy.situationMask);
                        DichotomyNode.TryGetValue("reference", ref Dichotomy.reference);
                        DichotomyNode.TryGetValue("nearID", ref Dichotomy.nearID);
                        DichotomyNode.TryGetValue("farID", ref Dichotomy.farID);
                        DichotomyNode.TryGetValue("nearDisplayName", ref Dichotomy.nearDisplayName);
                        DichotomyNode.TryGetValue("farDisplayName", ref Dichotomy.farDisplayName);

                        ConfigNode[] OverrideNodes = DichotomyNode.GetNodes("Override");
                        List<Override> parsedOverrides = new List<Override>(OverrideNodes.Length);

                        foreach (ConfigNode OverrideNode in OverrideNodes)
                        {
                            Override Override = new Override();
                            OverrideNode.TryGetValue("experimentID", ref Override.experimentID);
                            OverrideNode.TryGetValue("situationMask", ref Override.situationMask);

                            parsedOverrides.Add(Override);
                        }
                        Dichotomy.Overrides = parsedOverrides.ToArray();

                        parsedDichotomys.Add(Dichotomy);
                    }
                    planetData.faces = parsedDichotomys.ToArray();

                    ConfigNode[] RingNodes = bodyNode.GetNodes("RingSituation");

                    if (RingNodes.Length > 0)
                    {
                        Ring ring = new Ring();

                        RingNodes[0].TryGetValue("inclination", ref ring.inclination);
                        RingNodes[0].TryGetValue("LAN", ref ring.LAN);
                        RingNodes[0].TryGetValue("altMin", ref ring.altMin);
                        RingNodes[0].TryGetValue("altMax", ref ring.altMax);
                        RingNodes[0].TryGetValue("thickness", ref ring.thickness);
                        RingNodes[0].TryGetValue("HighLowSpeedCutoff", ref ring.HighLowSpeedCutoff);

                        planetData.ring = ring;
                    }

                    PlanetDatas[bodyName] = planetData;
                }
            }

            isLoaded = true;
        }
    }
}
