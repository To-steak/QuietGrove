using System.Collections;
using System.Reflection;
using NUnit.Framework;
using QuietGrove.Editor;
using UnityEngine;

namespace QuietGrove.Tests.EditMode
{
    /// <summary>
    /// 정의 편집기의 목록이 프로젝트의 에셋을 따라가는지 확인한다. 테스트하는 동안 창이 잠깐 열렸다 닫힌다.
    /// </summary>
    public class DefinitionEditorWindowTests
    {
        private DefinitionEditorWindow _window;

        /// <summary>
        /// 화면에 보이지 않는 창을 만든다.
        /// </summary>
        [SetUp]
        public void SetUp()
        {
            _window = ScriptableObject.CreateInstance<DefinitionEditorWindow>();
        }

        /// <summary>
        /// 만든 창을 닫는다.
        /// </summary>
        [TearDown]
        public void TearDown()
        {
            _window.Close();
        }

        /// <summary>
        /// 다른 탭에 가려진 창은 에셋이 바뀐 것을 듣지 못하므로, 보이게 될 때 목록을 다시 찾아야 한다.
        /// 놓친 상태는 목록을 비워서 만든다.
        /// </summary>
        [Test]
        public void FindsAssetsMissedWhileHidden()
        {
            IList assets = GetAssets();
            Assert.That(assets, Is.Not.Empty, "프로젝트에 Definition 에셋이 있어야 확인할 수 있다");
            assets.Clear();

            _window.Show();

            Assert.That(GetAssets(), Is.Not.Empty);
        }

        private IList GetAssets()
        {
            const string FIELD_NAME = "_assets";
            FieldInfo field = typeof(DefinitionEditorWindow).GetField(FIELD_NAME, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{nameof(DefinitionEditorWindow)}에 private 필드 {FIELD_NAME}이 없다. 이름이 바뀌었는지 확인한다");
            return (IList)field.GetValue(_window);
        }
    }
}
