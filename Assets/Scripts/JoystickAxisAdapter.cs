using System.Reflection;
using UnityEngine;

namespace DuoProject
{
    /// <summary>
    /// Reads axis from common joystick scripts by reflection.
    /// Supports:
    /// - Direction (Vector2)
    /// - Horizontal / Vertical (float)
    /// - InputVector (Vector2)
    /// - Value (Vector2)
    /// </summary>
    public class JoystickAxisAdapter
    {
        private Component source;
        private PropertyInfo directionProperty;
        private FieldInfo directionField;
        private PropertyInfo horizontalProperty;
        private FieldInfo horizontalField;
        private PropertyInfo verticalProperty;
        private FieldInfo verticalField;

        private JoystickAxisAdapter() { }

        public static JoystickAxisAdapter TryCreateFrom(GameObject go)
        {
            if (go == null) return null;

            // 1) Components on this object.
            var adapter = TryCreateFromComponents(go.GetComponents<Component>());
            if (adapter != null) return adapter;

            // 2) Components on parent object (common when handle child is assigned).
            if (go.transform.parent != null)
            {
                adapter = TryCreateFromComponents(go.transform.parent.GetComponents<Component>());
                if (adapter != null) return adapter;
            }

            // 3) Components on children (common when root is assigned and joystick script is nested).
            var childComponents = go.GetComponentsInChildren<Component>(true);
            adapter = TryCreateFromComponents(childComponents);
            if (adapter != null) return adapter;

            return null;
        }

        private static JoystickAxisAdapter TryCreateFromComponents(Component[] components)
        {
            for (int i = 0; i < components.Length; i++)
            {
                var c = components[i];
                if (c == null) continue;

                var t = c.GetType();
                var adapter = new JoystickAxisAdapter();
                adapter.source = c;

                adapter.directionProperty = FindVector2Property(t, "Direction")
                                            ?? FindVector2Property(t, "InputVector")
                                            ?? FindVector2Property(t, "Value");
                adapter.directionField = FindVector2Field(t, "Direction")
                                         ?? FindVector2Field(t, "InputVector")
                                         ?? FindVector2Field(t, "Value");

                adapter.horizontalProperty = FindFloatProperty(t, "Horizontal");
                adapter.horizontalField = FindFloatField(t, "Horizontal");
                adapter.verticalProperty = FindFloatProperty(t, "Vertical");
                adapter.verticalField = FindFloatField(t, "Vertical");

                var hasVector = adapter.directionProperty != null || adapter.directionField != null;
                var hasHV = (adapter.horizontalProperty != null || adapter.horizontalField != null)
                            && (adapter.verticalProperty != null || adapter.verticalField != null);

                if (hasVector || hasHV) return adapter;
            }
            return null;
        }

        public Vector2 Read()
        {
            if (source == null) return Vector2.zero;

            if (directionProperty != null)
            {
                object v = directionProperty.GetValue(source, null);
                if (v is Vector2) return (Vector2)v;
            }

            if (directionField != null)
            {
                object v = directionField.GetValue(source);
                if (v is Vector2) return (Vector2)v;
            }

            float x = 0f;
            float y = 0f;

            if (horizontalProperty != null)
            {
                object v = horizontalProperty.GetValue(source, null);
                if (v is float) x = (float)v;
            }
            else if (horizontalField != null)
            {
                object v = horizontalField.GetValue(source);
                if (v is float) x = (float)v;
            }

            if (verticalProperty != null)
            {
                object v = verticalProperty.GetValue(source, null);
                if (v is float) y = (float)v;
            }
            else if (verticalField != null)
            {
                object v = verticalField.GetValue(source);
                if (v is float) y = (float)v;
            }

            return new Vector2(x, y);
        }

        private static PropertyInfo FindVector2Property(System.Type t, string name)
        {
            var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null) return null;
            return p.PropertyType == typeof(Vector2) ? p : null;
        }

        private static FieldInfo FindVector2Field(System.Type t, string name)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return null;
            return f.FieldType == typeof(Vector2) ? f : null;
        }

        private static PropertyInfo FindFloatProperty(System.Type t, string name)
        {
            var p = t.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p == null) return null;
            return p.PropertyType == typeof(float) ? p : null;
        }

        private static FieldInfo FindFloatField(System.Type t, string name)
        {
            var f = t.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null) return null;
            return f.FieldType == typeof(float) ? f : null;
        }
    }
}

