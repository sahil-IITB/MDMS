export type AppLanguage = "en" | "hi";

const hindi: Record<string, string> = {
    "Dashboard": "डैशबोर्ड",
    "Bills & Payments": "बिल और भुगतान",
    "Meter Data": "मीटर डेटा",
    "Alerts": "अलर्ट",
    "Profile & Settings": "प्रोफ़ाइल और सेटिंग्स",
    "Zone dashboard": "ज़ोन डैशबोर्ड",
    "Meter management": "मीटर प्रबंधन",
    "User management": "उपयोगकर्ता प्रबंधन",
    "Reports & analytics": "रिपोर्ट और विश्लेषण",
    "Zone settings": "ज़ोन सेटिंग्स",
    "Zone Management": "ज़ोन प्रबंधन",
    "Meter Management": "मीटर प्रबंधन",
    "User & Role Management": "उपयोगकर्ता और भूमिका प्रबंधन",
    "Reports & Analytics": "रिपोर्ट और विश्लेषण",
    "Audit logs": "ऑडिट लॉग",
    "Settings": "सेटिंग्स",
    "Profile": "प्रोफ़ाइल",
    "Log out": "साइन आउट",
    "Logging out…": "साइन आउट हो रहा है…",
    "ZONE ADMIN": "ज़ोन प्रशासन",
    "ENTERPRISE": "एंटरप्राइज़",
    "MENU": "मेनू",
};

export function translateLabel(label: string, language: AppLanguage) {
    return language === "hi" ? hindi[label] ?? label : label;
}
