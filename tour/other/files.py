"""Lists the largest files under the current directory, skipping build output."""
import os

SKIP = {".git", "bin", "obj", "node_modules"}


def walk(root: str):
    for directory, dirs, files in os.walk(root):
        dirs[:] = [d for d in dirs if d not in SKIP]
        for name in files:
            path = os.path.join(directory, name)
            yield os.path.relpath(path, root), os.path.getsize(path)


largest = sorted(walk("."), key=lambda item: item[1], reverse=True)[:10]

for path, size in largest:
    print(f"{size:>8,} B  {path}")
