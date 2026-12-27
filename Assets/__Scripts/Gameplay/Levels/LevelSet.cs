using KK.Common;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BasketBounce.Gameplay.Levels
{
    public class LevelSet : MonoBehaviour
    {
		[SerializeField] List<LevelChunk> chunks;
		[SerializeField] int levelSetId;
		public string LevelSetName;
		public int LevelSetId => levelSetId;
		public List<LevelChunk> Chunks => chunks;

		private int? chunkSize;
		private int ChunkSize
		{
			get
			{
				if (!chunkSize.HasValue)
				{
					chunkSize = chunks.First().LevelCount;
                }

				return chunkSize.Value;
			}
		}

		LevelChunk currentChunk;
		int currentChunkIndex;

		private int? _levelCount;
		public int LevelCount
		{
			get
			{
				if (_levelCount == null)
				{
					var lastLevelCount = chunks.Last().LevelCount;
					_levelCount = ChunkSize * (chunks.Count - 1) + lastLevelCount;
					this.Log("Level count:", _levelCount);
				}

				return (int)_levelCount;
			}
		}

		public void Init()
		{
            foreach (var chunk in chunks)
            {
				chunk.Init();
            }
        }

		public void InitChunk(int level, LevelChunk existingChunk = null)
		{
			this.Log("Init with level", level);
			currentChunkIndex = level / ChunkSize;

			if (existingChunk == null)
				currentChunk = Instantiate(chunks[currentChunkIndex], transform);
			else
				currentChunk = existingChunk;
		}

		public LevelData GetLevel(int level)
		{
			if (level / ChunkSize != currentChunkIndex) // If level is not in current chunk
				CreateNewChunk(level);

			return currentChunk.GetLevel(level % ChunkSize);
		}

		public void CreateNewChunk(int level)
		{
			this.Log($"Swapping level chunk. Level: {level}, chunkSize: {ChunkSize}, index: {level / ChunkSize}");
			currentChunkIndex = level / ChunkSize;
			Destroy(currentChunk.gameObject);
			currentChunk = Instantiate(chunks[currentChunkIndex], transform);
		}
	}
}
