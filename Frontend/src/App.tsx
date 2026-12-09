import { Suspense } from "react";
import AppRoutes from "./app/routes";
import ThemeProvider from "./shared/context/ThemeProvider";

function App() {
    return (
        <ThemeProvider>
            <Suspense fallback={null}>
                <AppRoutes />
            </Suspense>
        </ThemeProvider>
    )
}

export default App;
