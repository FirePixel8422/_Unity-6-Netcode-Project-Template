using Fire_Pixel.Utility;
using UnityEngine;

public class Test : MonoBehaviour
{
    public InspectorTestStruct awda;

    [InspectorButton]
    private void SendStruct(string p, InspectorTestStruct testStruct, float x) => ScheduleHandler.Schedule(TestStruct, testStruct, 0.5f);
    private void TestStruct(InspectorTestStruct testStruct) => DebugLogger.Log(testStruct.Amount);

    [InspectorButton]
    private void SendInt(int value) => ScheduleHandler.Schedule(TestInt, value, 0.5f);
    private void TestInt(int value) => DebugLogger.Log(value);

    [InspectorButton]
    private void SendFloat(float value) => ScheduleHandler.Schedule(TestFloat, value, 0.5f);
    private void TestFloat(float value) => DebugLogger.Log(value);

    [InspectorButton]
    private void SendString(string value) => ScheduleHandler.Schedule(TestString, value, 0.5f);
    private void TestString(string value) => DebugLogger.Log(value);

    [InspectorButton]
    private void SendBool(bool value) => ScheduleHandler.Schedule(TestBool, value, 0.5f);
    private void TestBool(bool value) => DebugLogger.Log(value);

    [InspectorButton]
    private void SendVoid() => ScheduleHandler.Schedule(TestVoid, 0.5f);
    private void TestVoid() => DebugLogger.Log("Void method called!");

    [System.Serializable]
    public struct InspectorTestStruct
    {
        public int Amount;
        public Transform Target;
    }
}