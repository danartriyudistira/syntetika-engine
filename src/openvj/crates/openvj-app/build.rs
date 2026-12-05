fn main() {
    let config = slint_build::CompilerConfiguration::new().with_style("fluent-dark".into());
    slint_build::compile_with_config("ui/main.slint", config).expect("Slint UI failed to compile");

    // The Windows exe/taskbar icon. The file lives in the workspace's packaging folder.
    #[cfg(windows)]
    {
        let icon = std::path::Path::new(env!("CARGO_MANIFEST_DIR"))
            .join("../../packaging/windows/syntetika-visual.ico");
        println!("cargo:rerun-if-changed={}", icon.display());
        let mut res = winresource::WindowsResource::new();
        res.set_icon(icon.to_string_lossy().as_ref());
        res.compile().expect("the Windows icon resource failed to compile");
    }

    // Find Syphon.framework when running from `target/` (see openvj-media's build.rs), or
    // in Contents/Frameworks once packaged as an app.
    println!("cargo:rerun-if-env-changed=DEP_OPENVJ_MEDIA_SYPHON_FRAMEWORK_DIR");
    if let Ok(dir) = std::env::var("DEP_OPENVJ_MEDIA_SYPHON_FRAMEWORK_DIR") {
        println!("cargo:rustc-link-arg-bins=-Wl,-rpath,{dir}");
        println!("cargo:rustc-link-arg-bins=-Wl,-rpath,@executable_path/../Frameworks");
    }
}
