using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// 테스트 실행 도구(python/tools/run_unity_tests.py)가 제대로 도는지 보는 첫 테스트. Claude가 짬
// SampleScene을 켜고 물리를 stepCount 스텝 돌린 뒤, 숫자가 깨지지 않았는지(NaN·무한대)와
// 손끝(panda_hand_tcp)이 바닥 위에 있는지만 본다. 성능 기준(처짐 몇 mm 이하 등)은 넣지 않았다
// 스텝마다 손끝 위치와 관절 값을 data/runs/scene-smoke.jsonl에 남긴다
// 좌표: Unity 월드, Y 위. 거리는 m, 관절 값은 ArticulationBody.jointPosition 그대로(회전 관절 rad, 직선 관절 m)
// 이 테스트 어셈블리는 Assembly-CSharp(내 스크립트)를 참조할 수 없어서, 씬 오브젝트를 이름과 ArticulationBody로만 찾는다
public class SceneSmokeTest
{
    private const string SceneName = "SampleScene";
    private const string TcpName = "panda_hand_tcp";
    private const int StepCount = 150;          // 물리 50 Hz × 3 s

    [UnityTest]
    public IEnumerator Scene_RunsWithoutBreaking()
    {
        SceneManager.LoadScene(SceneName);
        yield return null;                       // 씬이 실제로 바뀌는 건 다음 프레임

        GameObject tcp = GameObject.Find(TcpName);
        Assert.IsNotNull(tcp, $"{TcpName}을 씬에서 못 찾음");
        ArticulationBody[] bodies = Object.FindObjectsByType<ArticulationBody>(FindObjectsSortMode.None);
        Assert.Greater(bodies.Length, 0, "ArticulationBody가 하나도 없음");

        string path = GetOutputPath("scene-smoke.jsonl");
        var lines = new StringBuilder();
        bool allFinite = true;

        for (int step = 0; step < StepCount; step++)
        {
            yield return new WaitForFixedUpdate();

            Vector3 tcpM = tcp.transform.position;
            bool stepFinite = IsFinite(tcpM);
            var line = new StringBuilder();
            line.Append("{\"step\":").Append(step);
            line.Append(",\"timeS\":").Append(Format(Time.fixedTime));
            line.Append(",\"tcpM\":[").Append(Format(tcpM.x)).Append(',').Append(Format(tcpM.y)).Append(',').Append(Format(tcpM.z)).Append(']');
            line.Append(",\"joints\":{");

            bool first = true;
            foreach (ArticulationBody body in bodies)
            {
                if (body.isRoot || body.jointType == ArticulationJointType.FixedJoint) continue;
                float value = body.jointPosition[0];
                stepFinite &= IsFinite(value);
                if (!first) line.Append(',');
                line.Append('"').Append(body.name).Append("\":").Append(Format(value));
                first = false;
            }

            line.Append("}}");
            lines.AppendLine(line.ToString());
            allFinite &= stepFinite;
        }

        File.WriteAllText(path, lines.ToString());
        Debug.Log($"[SceneSmokeTest] {StepCount} 스텝 기록 → {path}");

        Assert.IsTrue(allFinite, "NaN 또는 무한대가 나옴");
        Assert.Greater(tcp.transform.position.y, 0f, "손끝이 바닥(y = 0) 아래로 내려감");
    }

    // 저장소 루트/data/runs. Application.dataPath = <루트>/unity/panda-teleop-lab/Assets
    private static string GetOutputPath(string fileName)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "data", "runs"));
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, fileName);
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private static bool IsFinite(Vector3 v) => IsFinite(v.x) && IsFinite(v.y) && IsFinite(v.z);

    // JSON 숫자는 소수점이 '.'이어야 한다. 한국어 Windows에서도 같게 InvariantCulture
    private static string Format(float value) => value.ToString("R", CultureInfo.InvariantCulture);
}
