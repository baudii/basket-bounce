using UnityEngine;

namespace BasketBounce.Gameplay.Levels
{
    public class LevelSet : MonoBehaviour
    {
        [SerializeField] int levelSetId;

        public int LevelSetId => levelSetId;
        public string LevelSetName => name;
        public int LevelCount => transform.childCount;
        public LevelData GetLevel(int index) => transform.GetChild(index).GetComponent<LevelData>();
    }
}
