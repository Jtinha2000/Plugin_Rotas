using BlimpPlugin.Models.SubModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace BlimpPlugin.Extensions
{
    public static class Vector3Extensions
    {
        public static SVector3 GetSerializable(this Vector3 Original) => new SVector3(Original);
    }
}
