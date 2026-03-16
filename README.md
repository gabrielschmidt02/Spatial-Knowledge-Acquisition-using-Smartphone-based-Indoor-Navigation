# Smartphone-based Indoor Navigation (Unity & Vuforia)

This repository contains the Unity project for smartphone-based indoor navigation using the Vuforia Engine. The system enables localization and route guidance in indoor environments via image and target tracking.

## Prerequisites

* **Unity Version:** 2022.3.x (or higher)
* **Hardware:** ARCore-supported Android smartphone
* **Cable:** USB data cable for deployment

## Deployment Guide

Follow these steps to launch the application on a physical device:

### 1. Device Preparation
* Enable **Developer Options** in your smartphone's system settings.
* Within Developer Options, enable **USB Debugging**.
* Connect the smartphone to your workstation via USB cable. If prompted, allow access for the RSA key fingerprint.

### 2. Unity Project Setup
* Open the project in Unity Hub.
* Navigate to `File > Build Settings`.
* Select **Android** under the **Platform** list and click **Switch Platform**.
* Ensure your device is correctly identified in the **Run Device** dropdown menu.

### 3. Build & Run
* Click **Build and Run** in the Build Settings window.
* Specify a save location for the generated `.apk` file.
* Once compilation is complete, the app will automatically be deployed and launched on the connected smartphone.

## Logging Framework
The project includes specialized scripts for recording landmark dwell data and navigation data. Logs are stored in the smartphone's internal storage under:
`Android/data/com.DefaultCompany.NavigationTUB/files`

## License and Contact
Developed as part of a Bachelor's Thesis at the Technische Universität Berlin.