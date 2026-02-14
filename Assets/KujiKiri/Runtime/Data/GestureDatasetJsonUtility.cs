using System;
using System.Collections.Generic;
using UnityEngine;

namespace KujiKiri
{
    public static class GestureDatasetJsonUtility
    {
        [Serializable]
        private class StaticDatasetJson
        {
            public List<GestureSample> samples;
        }

        [Serializable]
        private class DynamicDatasetJson
        {
            public List<GestureSequence> sequences;
        }

        public static string ExportStaticDataset(StaticGestureDataset dataset)
        {
            var wrapper = new StaticDatasetJson { samples = dataset.Samples };
            return JsonUtility.ToJson(wrapper, true);
        }

        public static void ImportStaticDataset(StaticGestureDataset dataset, string json)
        {
            var data = JsonUtility.FromJson<StaticDatasetJson>(json);
            dataset.Clear();
            if (data.samples != null)
            {
                foreach (var sample in data.samples)
                {
                    dataset.AddSample(sample);
                }
            }
        }

        public static string ExportDynamicDataset(DynamicGestureDataset dataset)
        {
            var wrapper = new DynamicDatasetJson { sequences = dataset.Sequences };
            return JsonUtility.ToJson(wrapper, true);
        }

        public static void ImportDynamicDataset(DynamicGestureDataset dataset, string json)
        {
            var data = JsonUtility.FromJson<DynamicDatasetJson>(json);
            dataset.Clear();
            if (data.sequences != null)
            {
                foreach (var seq in data.sequences)
                {
                    dataset.AddSequence(seq);
                }
            }
        }
    }
}
