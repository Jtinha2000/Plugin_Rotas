using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Models.SubModels
{
    public class SVector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public SVector3()
        {
            
        }
        public SVector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        public SVector3(Vector3 Original) : this(Original.x, Original.y, Original.z)
        {

        }
        public Vector3 ReturnToOriginal() => new Vector3(X, Y, Z);
        public static SVector3 GetSerializable(Vector3 Original) => new SVector3(Original);
    }
}
