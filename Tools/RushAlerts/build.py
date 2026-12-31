"""Build the Android receiver using Unity's bundled JDK and Android SDK."""
from pathlib import Path
import io, subprocess, sys, tempfile, zipfile

root = Path(__file__).resolve().parent
android = Path(sys.argv[1])
dest = root.parents[1] / "Assets/Plugins/Android/RushAlerts.aar"
with tempfile.TemporaryDirectory() as temp:
    subprocess.run([android/"OpenJDK/bin/javac.exe", "--release", "8", "-classpath",
                    android/"SDK/platforms/android-35/android.jar", "-d", temp,
                    *sorted((root/"src").rglob("*.java"))], check=True)
    jar = io.BytesIO()
    with zipfile.ZipFile(jar, "w") as classes:
        for f in sorted(Path(temp).rglob("*.class")):
            classes.writestr(zipfile.ZipInfo(f.relative_to(temp).as_posix()), f.read_bytes())
    with zipfile.ZipFile(dest, "w") as lib:
        lib.writestr(zipfile.ZipInfo("AndroidManifest.xml"), (root/"AndroidManifest.xml").read_bytes())
        lib.writestr(zipfile.ZipInfo("classes.jar"), jar.getvalue())
        lib.writestr(zipfile.ZipInfo("R.txt"), "")
        lib.writestr(zipfile.ZipInfo("proguard.txt"), "-keep class com.flow.rushalerts.RushAlerts { *; }\n")
