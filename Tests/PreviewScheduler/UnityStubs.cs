// The production queue/scheduling logic is compiled unchanged. Only Unity's
// object ownership, explicit frame invocation and clock are replaced here.
namespace UnityEngine;

public class Object
{
    protected static void DontDestroyOnLoad(Object instance) { }
    protected static void Destroy(Object instance)
    {
        if (instance is GameObject gameObject)
            gameObject.Component?.GetType().GetMethod("OnDestroy", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                ?.Invoke(gameObject.Component, null);
    }
}

public class MonoBehaviour : Object
{
    protected MonoBehaviour(IntPtr ptr) { }
    public GameObject gameObject { get; internal set; } = null!;
}

public class GameObject(string name) : Object
{
    public static MonoBehaviour? LastComponent { get; private set; }
    public MonoBehaviour? Component { get; private set; }
    public string Name { get; } = name;
    public T AddComponent<T>() where T : MonoBehaviour
    {
        var component = (T)Activator.CreateInstance(typeof(T), IntPtr.Zero)!;
        component.gameObject = this;
        Component = LastComponent = component;
        return component;
    }
}

public static class Time
{
    public static float unscaledTime { get; set; }
}
