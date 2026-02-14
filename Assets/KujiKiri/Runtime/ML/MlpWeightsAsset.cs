using UnityEngine;

namespace KujiKiri
{
    [CreateAssetMenu(fileName = "MlpWeightsAsset", menuName = "KujiKiri/MLP Weights")]
    public class MlpWeightsAsset : ScriptableObject
    {
        [SerializeField] private MlpModel _model;

        public MlpModel Model
        {
            get => _model;
            set => _model = value;
        }
    }
}
