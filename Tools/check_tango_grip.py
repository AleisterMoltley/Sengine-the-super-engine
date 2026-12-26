"""Recompute the v1.14 Tango regression checks from the published measurement ZIP."""
import argparse
import csv
import io
import statistics
import zipfile


def require(ok, message):
    if not ok:
        raise ValueError(message)


def rows(archive, name):
    with archive.open(name) as stream:
        yield from csv.DictReader(io.TextIOWrapper(stream, encoding="utf-8"))


def check(archive):
    def compare(samples, keys, label):
        values = [statistics.median(float(s[k]) for s in samples) for k in keys]
        print(f"{label} median in mm   {values[0]:.3f} -> {values[1]:.3f}   n={len(samples)}")
        require(values[1] < values[0], label)

    grips = list(rows(archive, "all-grips.csv"))
    require(len(grips) == 44246, "Incomplete grip scan")
    for i, g in enumerate(grips):
        require((int(g["role"]), int(g["frame"])) == divmod(i, 22123), "Frame mismatch")
        require(int(g["new_crossings"]) == 0, "Grip mesh intersection")
    closed = [g for g in grips if min(float(g[k]) for k in ("old_curl_weight", "new_curl_weight")) > .999]
    keys = ("old_closest_vertices_mm", "new_closest_vertices_mm")
    compare(grips, keys, "All poses")
    compare(closed, keys, "Matched holds")
    for role in ("0", "1"):
        compare([g for g in closed if g["role"] == role], keys, f"Closed role {role}")
    baked = list(rows(archive, "fingers.csv"))
    require(len(baked) == 400, "Incomplete mesh sample")
    compare(baked, keys, "Baked sample")
    for pose in baked:
        g = grips[int(float(pose["role"])) * 22123 + int(float(pose["frame"]))]
        require(all(abs(float(g[k]) - float(pose[k])) < .01 for k in keys), "Skinning mismatch")

    tips = list(rows(archive, "fingertips.csv"))
    require(len(tips) == 384, "Missing fingertip measurements")
    medians = [
        statistics.median(float(t[version + "_" + finger + "_mm"])
                          for t in tips for finger in ("index", "middle", "ring", "little"))
        for version in ("old", "new")
    ]
    require(medians[1] < medians[0], "Fingertip distance")
    print(f"Four fingertips median in mm   {medians[0]:.3f} -> {medians[1]:.3f}")

    summary = {(r["version"], r["role"], r["body"]): r for r in rows(archive, "arms.csv")}
    errors = {(r, k): [] for r in ("leader", "follower") for k in ("M", "F")}
    for row in rows(archive, "frames.csv"):
        if row["source"] in ("VISGRAF_0", "VISGRAF_1"):
            role = "leader" if row["source"].endswith("_0") else "follower"
            group = errors[role, row["rig"]]
            require(int(row["frame"]) == len(group), "Missing or duplicate actor frame")
            group.append(float(row["mean_mm"]))
    for (role, rig), samples in errors.items():
        require(len(samples) == 22123, "Incomplete actor track")
        old, new = (float(summary[v, role, rig]["mean_14_mm"]) for v in ("1.13", "1.14"))
        require(abs(new - statistics.mean(samples)) < .001 and new < old, "Landmark error")
        print(f"{role} {rig} mean in mm   {old:.3f} -> {new:.3f}")

    support = list(rows(archive, "support.csv"))
    require(len(support) == 896, "Support count changed")
    for interval in support:
        for key in ("drift_mm", "travel_mm", "y_range_mm"):
            require(interval["old_" + key] == interval["new_" + key], "Support change")
        require(float(interval["new_drift_mm"]) < .01, "Anchor drift")
    for name, count, field in (
        ("toe-1.14.csv", 44246, "crossing_triangle_pairs"),
        ("skintFull-triangles.csv", 2000, "crossing_pairs"),
        ("reel24-triangles.csv", 786, "crossing_pairs"),
    ):
        scans = list(rows(archive, name))
        require(len(scans) == count and all(int(s[field]) == 0 for s in scans), name)
    print("Support and intersection checks passed")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("archive", help="Path to Sengine-Tango-Grip-Measurements.zip")
    with zipfile.ZipFile(parser.parse_args().archive) as source:
        check(source)
