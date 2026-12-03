using System.Reflection;
using NUnit.Framework;

namespace QuietGrove.Tests.PlayMode
{
    /// <summary>
    /// 테스트가 private 필드에 닿는 통로.
    /// </summary>
    public static class PrivateFieldAccess
    {
        /// <summary>
        /// private 필드에 값을 넣는다. 필드가 없으면 테스트가 실패한다.
        /// </summary>
        /// <param name="owner">필드를 가진 객체</param>
        /// <param name="fieldName">필드 이름</param>
        /// <param name="value">넣을 값</param>
        public static void Set(object owner, string fieldName, object value)
        {
            FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{owner.GetType().Name}에 private 필드 {fieldName}이 없다. 이름이 바뀌었는지 확인한다");
            field.SetValue(owner, value);
        }

        /// <summary>
        /// private 필드의 값을 꺼낸다. 필드가 없으면 테스트가 실패한다.
        /// </summary>
        /// <param name="owner">필드를 가진 객체</param>
        /// <param name="fieldName">필드 이름</param>
        /// <returns>필드의 값</returns>
        public static object Get(object owner, string fieldName)
        {
            FieldInfo field = owner.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"{owner.GetType().Name}에 private 필드 {fieldName}이 없다. 이름이 바뀌었는지 확인한다");
            return field.GetValue(owner);
        }
    }
}
