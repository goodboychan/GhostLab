using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEditor.Build;

namespace GhostLab.Editor
{
    // Store manifest policy:
    // - GhostLab is hands-only. Declare hand tracking as required so Horizon OS and the store
    //   do not present it as a controller app that can launch without any usable input.
    // - Saved reviews, clips and pairing data stay on the headset. Disable Android backup,
    //   which the store's security review flags when it is not explicitly false.
    sealed class QuestStoreManifest : IPostGenerateGradleAndroidProject
    {
        const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
        const string HandTracking = "oculus.software.handtracking";

        // XR Hands writes an optional hand-tracking feature at order 10. Run after it.
        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            var document = new XmlDocument { PreserveWhitespace = true };
            document.Load(manifestPath);
            XmlElement manifest = document.DocumentElement;
            if (manifest == null || manifest.Name != "manifest")
                throw new BuildFailedException("Unexpected Android manifest at " + manifestPath);

            XmlElement feature = null;
            foreach (XmlElement candidate in manifest.GetElementsByTagName("uses-feature"))
                if (candidate.GetAttribute("name", AndroidNamespace) == HandTracking) { feature = candidate; break; }
            if (feature == null)
            {
                feature = document.CreateElement("uses-feature");
                XmlAttribute name = document.CreateAttribute("android", "name", AndroidNamespace);
                name.Value = HandTracking;
                feature.SetAttributeNode(name);
                manifest.AppendChild(feature);
            }
            XmlAttribute required = feature.GetAttributeNode("required", AndroidNamespace);
            if (required == null)
            {
                required = document.CreateAttribute("android", "required", AndroidNamespace);
                feature.SetAttributeNode(required);
            }
            required.Value = "true";

            var application = manifest.SelectSingleNode("application") as XmlElement;
            if (application == null)
                throw new BuildFailedException("The Android manifest has no application element at " + manifestPath);
            SetAndroidAttribute(document, application, "allowBackup", "false");
            document.Save(manifestPath);
        }

        static void SetAndroidAttribute(XmlDocument document, XmlElement element, string name, string value)
        {
            XmlAttribute attribute = element.GetAttributeNode(name, AndroidNamespace);
            if (attribute == null)
            {
                attribute = document.CreateAttribute("android", name, AndroidNamespace);
                element.SetAttributeNode(attribute);
            }
            attribute.Value = value;
        }
    }
}
