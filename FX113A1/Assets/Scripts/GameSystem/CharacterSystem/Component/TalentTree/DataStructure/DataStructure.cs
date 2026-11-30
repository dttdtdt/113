using System.Collections.Generic;
using UnityEngine;

namespace GameSystem.CharacterSystem.Component.TalentTree.DataStructure
{
    public class DataStructure<T>
    {

        public T Value { get; set; }
        public int layer;
        public List<DataStructure<T>> Parent { get; set; } = new();
        public List<DataStructure<T>> Children { get; } = new();

        public DataStructure(T value)
        {
            Value = value;
        }

        public DataStructure<T> AddChild(T value)
        {
            var child = new DataStructure<T>(value);
            child.Parent.Add(this);
            child.layer = layer + 1;
            Children.Add(child);
            return child;
        }

        public void LinkChild(DataStructure<T> value)
        {
            if (layer + 1 == value.layer)
            {
                Children.Add(value);
                value.Parent.Add(this);
            }
        }

        public void RemoveChild(DataStructure<T> child)
        {
            Children.Remove(child);
            child.Parent.Remove(this);
        }

        public void RemoveParent(DataStructure<T> parent)
        {
            Parent.Remove(parent);
            parent.Children.Remove(this);
        }

    }
    
}
