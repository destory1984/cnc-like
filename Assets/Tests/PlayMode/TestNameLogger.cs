using System;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using UnityEngine;

[assembly: Game.Tests.TestNameLogger]

namespace Game.Tests
{
    /// <summary>Writes each test's name to the player log, so a hung batch run shows where it stopped.</summary>
    [AttributeUsage(AttributeTargets.Assembly)]
    public class TestNameLogger : Attribute, ITestAction
    {
        public ActionTargets Targets => ActionTargets.Test;
        public void BeforeTest(ITest test) => Debug.Log($"[test] start {test.FullName} (timeScale {Time.timeScale})");
        public void AfterTest(ITest test) { }
    }
}
