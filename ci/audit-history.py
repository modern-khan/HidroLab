"""Redacted, dependency-free heuristic audit of reachable Git history."""
import re
import subprocess
import sys
from collections import Counter

# Split the examples so this scanner's own source does not match its rules.
RULES = {
    "private-key": rb"-----BEGIN (?:RSA |EC |DSA |OPENSSH |ENCRYPTED )?PRIVATE KEY-----",
    "github-token": rb"\b(?:gh[pousr]_[A-Za-z0-9]{36,255}|github_pat_[A-Za-z0-9_]{40,255})\b",
    "aws-access-key": rb"\b(?:AKIA|ASIA)[A-Z0-9]{16}\b",
    "google-api-key": rb"\bAIza[0-9A-Za-z_-]{35}\b",
    "slack-token": rb"\bxox[baprs]-[0-9A-Za-z-]{20,}\b",
    "stripe-secret": rb"\b(?:sk|rk)_(?:live|test)_[0-9A-Za-z]{20,}\b",
    "jwt": rb"\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{16,}\b",
    "generic-secret": rb'(?im)\b(?:api[_-]?key|access[_-]?token|client[_-]?secret|password|passwd|secret[_-]?key)\b\s*[:=]\s*["\x27]([A-Za-z0-9_+=/@.-]{16,})["\x27]',
    "credential-url": rb"https?://[^/\s:@]+:[^/\s@]{6,}@[^/\s]+",
}
PATTERNS = {name: re.compile(pattern) for name, pattern in RULES.items()}
RISK_PATH = re.compile(r"(?:^|/)(?:\.env(?:\..+)?|id_(?:rsa|ed25519|ecdsa)|credentials\.json|secrets\.json|[^/]+\.(?:pfx|p12|pem|key|kdbx))$", re.I)

def git(*args):
    return subprocess.check_output(["git", *args])

def audit():
    objects = {}
    for line in git("rev-list", "--objects", "--all").splitlines():
        sha, _, path = line.partition(b" ")
        objects[sha] = path
    proc = subprocess.Popen(["git", "cat-file", "--batch"], stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    counts = Counter()
    findings = set()
    for sha, path in objects.items():
        proc.stdin.write(sha + b"\n")
        proc.stdin.flush()
        header = proc.stdout.readline().split()
        if len(header) != 3:
            raise RuntimeError("Unexpected Git object header")
        kind, size = header[1].decode(), int(header[2])
        data = proc.stdout.read(size)
        if len(data) != size or proc.stdout.read(1) != b"\n":
            raise RuntimeError("Incomplete Git object")
        counts[kind] += 1
        if kind not in ("blob", "commit", "tag"):
            continue
        if kind == "blob" and path:
            name = path.decode("utf-8", "replace")
            if RISK_PATH.search(name) and not name.endswith(".env.example"):
                findings.add(("risk-file-name", sha.decode(), 0))
        # Binary bytes are not interpreted as text. No binary extraction claims.
        if b"\x00" in data[:8192]:
            counts["binary_skipped"] += 1
            continue
        counts["text_scanned"] += 1
        for rule, pattern in PATTERNS.items():
            for match in pattern.finditer(data):
                findings.add((rule, sha.decode(), data.count(b"\n", 0, match.start()) + 1))
    proc.stdin.close()
    if proc.wait() != 0:
        raise RuntimeError("git cat-file failed")
    print("Reachable commits:", git("rev-list", "--all", "--count").decode().strip())
    print("Objects:", len(objects), "counts:", dict(counts))
    for rule, sha, line in sorted(findings):
        print("REVIEW", rule, "object", sha, "line", line)
    print("Potential findings:", len(findings))
    return 1 if findings else 0

def selftest():
    tests = {
        "private-key": b"-----BEGIN " + b"PRIVATE KEY-----",
        "github-token": b"gh" + b"p_" + b"A" * 36,
        "aws-access-key": b"AK" + b"IA" + b"A" * 16,
        "generic-secret": b"api_key = " + b'"' + b"a" * 24 + b'"',
    }
    for rule, value in tests.items():
        assert PATTERNS[rule].search(value), rule
    assert not PATTERNS["generic-secret"].search(b'api_key = "short"')
    print("Audit self-test passed")

if __name__ == "__main__":
    selftest()
    sys.exit(audit())
