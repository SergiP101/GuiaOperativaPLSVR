window.plsvrStorage = {
    get: (key) => localStorage.getItem(key),
    set: (key, value) => localStorage.setItem(key, value),
    remove: (key) => localStorage.removeItem(key)
};

window.plsvrTheme = {
    set: (mode) => {
        document.documentElement.setAttribute("data-theme", mode);
        document.body.setAttribute("data-theme", mode);
    }
};
