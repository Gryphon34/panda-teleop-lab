"""Unity 테스트를 배치 모드로 돌리고 결과를 요약한다. Claude가 짬.

Unity 에디터에서 이 프로젝트를 열어 둔 채로는 못 돌린다(같은 프로젝트를 두 번 열 수 없다). 에디터를 닫고 쓴다.
에디터 버전은 ProjectSettings/ProjectVersion.txt에서 읽고, Unity Hub 설치 폴더(기본·보조)에서 찾는다.
테스트가 남긴 측정 파일은 저장소 루트의 data/runs/에 있다.

사용: python -I python/tools/run_unity_tests.py [--mode playmode|editmode] [--filter 이름] [--timeout 초]
종료 코드: 0 전부 통과, 1 실패가 있음, 2 시간 초과, 3 실행 못 함(에디터 없음·결과 파일 없음 등)
"""
import argparse
import json
import os
import pathlib
import re
import subprocess
import sys
import xml.etree.ElementTree as ET

ROOT = pathlib.Path(__file__).resolve().parents[2]
PROJECT = ROOT / "unity" / "panda-teleop-lab"
OUT_DIR = ROOT / "data" / "test-results"
MESSAGE_LENGTH = 400


def read_editor_version():
    text = (PROJECT / "ProjectSettings" / "ProjectVersion.txt").read_text(encoding="utf-8")
    return re.search(r"m_EditorVersion:\s*(\S+)", text).group(1)


def find_editor(version):
    candidates = [pathlib.Path(r"C:\Program Files\Unity\Hub\Editor")]
    secondary = pathlib.Path(os.environ.get("APPDATA", "")) / "UnityHub" / "secondaryInstallPath.json"

    if secondary.exists():
        # 파일 내용은 따옴표로 감싼 경로 문자열 하나다
        candidates.append(pathlib.Path(json.loads(secondary.read_text(encoding="utf-8"))))

    for folder in candidates:
        exe = folder / version / "Editor" / "Unity.exe"
        if exe.exists():
            return exe

    return None


def run(editor, mode, test_filter, timeout):
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    results = OUT_DIR / f"{mode}.xml"
    log = OUT_DIR / f"{mode}.log"

    # 지난 결과를 이번 결과로 읽지 않게 먼저 지운다
    results.unlink(missing_ok=True)

    command = [str(editor), "-batchmode", "-projectPath", str(PROJECT), "-runTests", "-testPlatform", mode, "-testResults", str(results), "-logFile", str(log)]

    if test_filter:
        command += ["-testFilter", test_filter]

    print(f"실행: Unity {mode} 테스트 (로그 {log})", flush=True)

    try:
        done = subprocess.run(command, stdin=subprocess.DEVNULL, timeout=timeout)
    except subprocess.TimeoutExpired:
        print(f"{timeout}초 안에 끝나지 않았다", file=sys.stderr)
        return 2

    if not results.exists():
        print(f"결과 파일이 없다 (Unity 종료 코드 {done.returncode}). 에디터가 이 프로젝트를 열고 있지 않은지, 컴파일 오류가 없는지 로그를 본다: {log}", file=sys.stderr)
        return 3

    return summarize(results)


def summarize(results):
    root = ET.parse(results).getroot()
    cases = root.iter("test-case")
    failed = 0

    for case in cases:
        name = case.get("fullname")
        result = case.get("result")
        seconds = float(case.get("duration", "0"))
        print(f"  {result:<8} {seconds:7.2f} s  {name}")

        if result == "Failed":
            failed += 1
            message = case.findtext("failure/message", default="").strip()
            print(f"           {message[:MESSAGE_LENGTH]}")

        output = case.findtext("output", default="").strip()

        if output:
            print("           출력: " + output[:MESSAGE_LENGTH].replace("\n", "\n                 "))

    print(f"합계: {root.get('total')}개, 통과 {root.get('passed')}, 실패 {root.get('failed')}, 건너뜀 {root.get('skipped')}")
    return 1 if failed > 0 else 0


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--mode", choices=["playmode", "editmode"], default="playmode")
    parser.add_argument("--filter", default="")
    parser.add_argument("--timeout", type=int, default=900)
    args = parser.parse_args()

    version = read_editor_version()
    editor = find_editor(version)

    if editor is None:
        print(f"Unity {version}을 찾지 못했다", file=sys.stderr)
        return 3

    return run(editor, args.mode, args.filter, args.timeout)


if __name__ == "__main__":
    sys.exit(main())
