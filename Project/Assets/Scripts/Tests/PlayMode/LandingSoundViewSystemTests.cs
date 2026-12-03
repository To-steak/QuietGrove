using System.Collections.Generic;
using NUnit.Framework;
using QuietGrove.Components;
using QuietGrove.Definitions;
using QuietGrove.Entities;
using QuietGrove.Presentation.ViewContexts;
using QuietGrove.Presentation.Views;
using QuietGrove.Presentation.ViewSystems;
using QuietGrove.Records;
using UnityEngine;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 착지 기록이 있을 때만 착지 소리를 내는지 확인한다. 땅마다 고르는 일은 FootstepSoundViewSystemTests가 확인한다.
    /// </summary>
    public class LandingSoundViewSystemTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private readonly List<LandingRecord> _landingRecords = new List<LandingRecord>();
        private EntityStorage _storage;
        private ViewContext _viewContext;
        private ModelView _model;
        private FootstepDefinition _default;

        /// <summary>
        /// 모델이 붙은 엔티티와 기본 소리를 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _landingRecords.Clear();
            GameObject modelObject = new GameObject("Model");
            _createdObjects.Add(modelObject);
            _model = modelObject.AddComponent<ModelView>();
            _model.audioSource = modelObject.AddComponent<AudioSource>();

            _default = ScriptableObject.CreateInstance<FootstepDefinition>();
            _createdObjects.Add(_default);
            _default.landingSound = AudioClip.Create("Landing", 4800, 1, 48000, false);
            _createdObjects.Add(_default.landingSound);

            _storage = new EntityStorage();
            _storage.CreateEntity(new EntityTemplate { position = new PositionComponent() });
            _viewContext = new ViewContext();
            _viewContext.models.Add(0, _model);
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
        /// 착지 기록이 있으면 착지 소리를 낸다.
        /// </summary>
        [Test]
        public void PlaysLandingSound()
        {
            _landingRecords.Add(new LandingRecord());

            Render();

            Assert.That(_model.audioSource.resource, Is.SameAs(_default.landingSound));
        }

        /// <summary>
        /// 착지 기록이 없으면 소리를 내지 않는다.
        /// </summary>
        [Test]
        public void StaysSilentWithoutRecord()
        {
            Render();

            Assert.That(_model.audioSource.resource == null, Is.True);
        }

        private void Render()
        {
            TerrainLayerSingletonComponent terrainLayer = new TerrainLayerSingletonComponent();
            LandingSoundViewSystem.Render(
                _landingRecords, _storage.positions, in terrainLayer, new FootstepDefinition[0], _default, _viewContext);
        }
    }
}
