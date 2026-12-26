// swift-tools-version:5.9
import PackageDescription

let package = Package(
    name: "ShiYing",
    platforms: [.macOS(.v13)],
    products: [
        .library(name: "ShiYingCore", targets: ["ShiYingCore"]),
        .executable(name: "shiying", targets: ["shiying"]),
        .executable(name: "ShiYingApp", targets: ["ShiYingApp"]),
    ],
    targets: [
        .target(name: "ShiYingCore"),
        .executableTarget(name: "shiying", dependencies: ["ShiYingCore"]),
        .executableTarget(name: "ShiYingApp", dependencies: ["ShiYingCore"], path: "App/Sources"),
        .testTarget(name: "ShiYingCoreTests", dependencies: ["ShiYingCore"]),
    ]
)
