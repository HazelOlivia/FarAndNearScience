using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NearAndFarScience
{
    public class ModuleScienceExperimentDichotomy : PartModule
    {
        public string[] ExperimentDichotomy = { };

        public override void OnLoad(ConfigNode node)
        {
            base.OnLoad(node);
          
            ConfigNode[] configNodes = node.GetNodes("ExperimentDichotomy");

            ExperimentDichotomy = new string[configNodes.Length];

            for (int i = 0; i < configNodes.Length; i++)
            {
                string name = "";
                configNodes[i].TryGetValue("name", ref name);
                ExperimentDichotomy[i] = name;
            }
        }
    }
}
