using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using UnityEngine;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 발이 닿았을 때 발밑에 맞는 소리를 고르는지 확인한다.
    /// </summary>
    public class FootstepSoundViewSystemTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private ModelView _model;
        private FootstepDefinition _grass;
        private FootstepDefinition _sand;
        private FootstepDefinition _default;
        private TerrainLayerSingletonComponent _terrainLayer;
        // 다른 테스트의 물체와 겹치지 않는 자리
        private static readonly Vector3 TERRAIN_POSITION = new Vector3(1000f, 5f, 1000f);
        // 오른쪽(+X) 절반은 모래, 왼쪽 절반의 뒤(-Z)는 풀, 앞(+Z)은 어느 설정에도 없는 레이어다
        private static readonly Vector3 GRASS_POSITION = TERRAIN_POSITION + new Vector3(4f, 0f, 4f);
        private static readonly Vector3 SAND_POSITION = TERRAIN_POSITION + new Vector3(12f, 0f, 4f);
        private static readonly Vector3 UNKNOWN_POSITION = TERRAIN_POSITION + new Vector3(4f, 0f, 12f);
        private const int GROUND_LAYER = 6;
        private const float TERRAIN_SIZE = 16f;

        /// <summary>
        /// 세 레이어를 칠한 Terrain과 모델이 붙은 엔티티를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _terrainLayer = new TerrainLayerSingletonComponent { layers = 1 << GROUND_LAYER };
            TerrainLayer grassLayer = Track(new TerrainLayer());
            TerrainLayer sandLayer = Track(new TerrainLayer());
            TerrainLayer unknownLayer = Track(new TerrainLayer());
            CreateTerrain(grassLayer, sandLayer, unknownLayer);

            _grass = CreateDefinition(grassLayer);
            _sand = CreateDefinition(sandLayer);
            _default = CreateDefinition(null);

            _storage = new EntityStorage();
            _viewContext = new ViewContext();
            GameObject modelObject = Track(new GameObject("Model"));
            _model = modelObject.AddComponent<ModelView>();
            _model.audioSource = modelObject.AddComponent<AudioSource>();
        }

        /// <summary>
        /// 만든 것을 모두 없앤다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        /// <summary>
        /// 발밑에 가장 진하게 칠해진 레이어의 소리를 낸다.
        /// </summary>
        [Test]
        public void PlaysSoundOfPaintedLayer()
        {
            CreateEntity(GRASS_POSITION, 0f);
            Step(1f);
            Assert.That(_model.audioSource.resource, Is.SameAs(_grass.sound));

            _storage.positions.values[0] = new PositionComponent { previous = SAND_POSITION, current = SAND_POSITION };
            Step(1f);
            Assert.That(_model.audioSource.resource, Is.SameAs(_sand.sound));
        }

        /// <summary>
        /// 달리면 같은 땅의 달리는 소리를 내고, 다시 걸으면 걷는 소리를 낸다.
        /// </summary>
        [Test]
        public void PlaysRunSoundWhileRunning()
        {
            CreateEntity(GRASS_POSITION, 0f);
            _storage.runs.values[0].isRunning = true;
            Step(1f);
            Assert.That(_model.audioSource.resource, Is.SameAs(_grass.runSound));

            _storage.runs.values[0].isRunning = false;
            Step(1f);
            Assert.That(_model.audioSource.resource, Is.SameAs(_grass.sound));
        }

        /// <summary>
        /// 어느 설정에도 없는 레이어에서는 기본 소리를 낸다.
        /// </summary>
        [Test]
        public void PlaysDefaultSoundOnUnknownLayer()
        {
            CreateEntity(UNKNOWN_POSITION, 0f);

            Step(1f);

            Assert.That(_model.audioSource.resource, Is.SameAs(_default.sound));
        }

        /// <summary>
        /// Terrain 위에 놓인 메시를 밟으면 기본 소리를 낸다.
        /// </summary>
        [Test]
        public void PlaysDefaultSoundOnMesh()
        {
            GameObject box = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            box.layer = GROUND_LAYER;
            box.transform.position = GRASS_POSITION + Vector3.up * 0.5f;
            Physics.SyncTransforms();
            CreateEntity(GRASS_POSITION + Vector3.up, 0f);

            Step(1f);

            Assert.That(_model.audioSource.resource, Is.SameAs(_default.sound));
        }

        /// <summary>
        /// 발이 닿은 표시가 없으면 소리를 내지 않는다.
        /// </summary>
        [Test]
        public void StaysSilentWithoutFootstep()
        {
            CreateEntity(GRASS_POSITION, 0f);

            Render();

            Assert.That(_model.audioSource.resource == null, Is.True);
        }

        /// <summary>
        /// 떨어지는 중에는 소리를 내지 않고, 그때의 표시가 착지한 뒤에 소리를 내지도 않는다.
        /// </summary>
        [Test]
        public void StaysSilentWhileFalling()
        {
            CreateEntity(GRASS_POSITION, 3f);

            Step(1f);
            _storage.falls.values[0] = new FallComponent();
            Render();

            Assert.That(_model.audioSource.resource == null, Is.True);
        }

        /// <summary>
        /// 발이 닿은 동작의 비중이 절반보다 작으면 소리를 내지 않는다.
        /// </summary>
        [Test]
        public void StaysSilentWhenWeightIsLow()
        {
            CreateEntity(GRASS_POSITION, 0f);

            Step(0.4f);

            Assert.That(_model.audioSource.resource == null, Is.True);
        }

        private void Step(float weight)
        {
            _model.footstepWeight = weight;
            Render();
        }

        private void Render()
        {
            FootstepSoundViewSystem.Render(
                _storage.positions,
                _storage.velocities,
                _storage.runs,
                _storage.falls,
                in _terrainLayer,
                new[] { _grass, _sand },
                _default,
                _viewContext);
        }

        private void CreateEntity(Vector3 position, float fallSpeed)
        {
            EntityTemplate template = new EntityTemplate
            {
                position = new PositionComponent { previous = position, current = position },
                velocity = new VelocityComponent { value = Vector3.forward },
                run = new RunComponent(),
                fall = new FallComponent { speed = fallSpeed }
            };
            _storage.CreateEntity(in template);
            _viewContext.models.Add(_storage.positions.GetEntity(0), _model);
        }

        private FootstepDefinition CreateDefinition(TerrainLayer paintedLayer)
        {
            FootstepDefinition definition = Track(ScriptableObject.CreateInstance<FootstepDefinition>());
            definition.paintedLayers = paintedLayer == null ? new TerrainLayer[0] : new[] { paintedLayer };
            definition.sound = Track(AudioClip.Create("Footstep", 4800, 1, 48000, false));
            definition.runSound = Track(AudioClip.Create("RunFootstep", 4800, 1, 48000, false));
            return definition;
        }

        private void CreateTerrain(TerrainLayer grassLayer, TerrainLayer sandLayer, TerrainLayer unknownLayer)
        {
            TerrainData terrainData = Track(new TerrainData());
            terrainData.heightmapResolution = 33;
            terrainData.alphamapResolution = 16;
            terrainData.size = new Vector3(TERRAIN_SIZE, 10f, TERRAIN_SIZE);
            terrainData.terrainLayers = new[] { grassLayer, sandLayer, unknownLayer };

            int resolution = terrainData.alphamapResolution;
            float[,,] weights = new float[resolution, resolution, 3];
            for (int row = 0; row < resolution; row++)
            {
                for (int column = 0; column < resolution; column++)
                {
                    int strongest = column >= resolution / 2 ? 1 : row >= resolution / 2 ? 2 : 0;
                    for (int layerIndex = 0; layerIndex < 3; layerIndex++)
                    {
                        weights[row, column, layerIndex] = layerIndex == strongest ? 0.6f : 0.2f;
                    }
                }
            }

            terrainData.SetAlphamaps(0, 0, weights);
            GameObject terrain = Track(Terrain.CreateTerrainGameObject(terrainData));
            terrain.layer = GROUND_LAYER;
            terrain.transform.position = TERRAIN_POSITION;
            Physics.SyncTransforms();
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
