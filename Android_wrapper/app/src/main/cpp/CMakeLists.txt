# For more information about using CMake with Android Studio, read the
# documentation: https://d.android.com/studio/projects/add-native-code.html.
# For more examples on how to use CMake, see https://github.com/android/ndk-samples.

# Sets the minimum CMake version required for this project.
cmake_minimum_required(VERSION 3.22.1)
project("android_wrapper")


add_library(
        pjwrapper
        SHARED
        pjwrapper.cpp
)
add_library(pj STATIC IMPORTED)
set_target_properties(pj PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjlib/lib/libpj-aarch64-unknown-linux-android.a
)

add_library(pjlibutil STATIC IMPORTED)
set_target_properties(pjlibutil PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjlib-util/lib/libpjlib-util-aarch64-unknown-linux-android.a
)

add_library(pjmedia STATIC IMPORTED)
set_target_properties(pjmedia PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjmedia/lib/libpjmedia-aarch64-unknown-linux-android.a
)

add_library(pjsip STATIC IMPORTED)
set_target_properties(pjsip PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjsip/lib/libpjsip-aarch64-unknown-linux-android.a
)

add_library(pjsua STATIC IMPORTED)
set_target_properties(pjsua PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjsip/lib/libpjsua-aarch64-unknown-linux-android.a
)


add_library(pjsipua STATIC IMPORTED)
set_target_properties(pjsipua PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjsip/lib/libpjsip-ua-aarch64-unknown-linux-android.a
)

add_library(pjsipsimple STATIC IMPORTED)
set_target_properties(pjsipsimple PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjsip/lib/libpjsip-simple-aarch64-unknown-linux-android.a
)

add_library(pjnath STATIC IMPORTED)
set_target_properties(pjnath PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjnath/lib/libpjnath-aarch64-unknown-linux-android.a
)

add_library(pjmedia_codec STATIC IMPORTED)
set_target_properties(pjmedia_codec PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjmedia/lib/libpjmedia-codec-aarch64-unknown-linux-android.a
)

add_library(pjsdp STATIC IMPORTED)
set_target_properties(pjsdp PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjmedia/lib/libpjsdp-aarch64-unknown-linux-android.a
)

add_library(pjmedia_audiodev STATIC IMPORTED)
set_target_properties(pjmedia_audiodev PROPERTIES
        IMPORTED_LOCATION
        D:/CallerIDApp/pjproject-2.13.1/pjmedia/lib/libpjmedia-audiodev-aarch64-unknown-linux-android.a
)

# Declares the project name. The project name can be accessed via ${ PROJECT_NAME},
# Since this is the top level CMakeLists.txt, the project name is also accessible
# with ${CMAKE_PROJECT_NAME} (both CMake variables are in-sync within the top level
# build script scope).
target_compile_definitions(
        pjwrapper PRIVATE
        PJ_AUTOCONF=1
)

# Creates and names a library, sets it as either STATIC
# or SHARED, and provides the relative paths to its source code.
# You can define multiple libraries, and CMake builds them for you.
# Gradle automatically packages shared libraries with your APK.
#
# In this top level CMakeLists.txt, ${CMAKE_PROJECT_NAME} is used to define
# the target library name; in the sub-module's CMakeLists.txt, ${PROJECT_NAME}
# is preferred for the same purpose.
#
# In order to load a library into your app from Java/Kotlin, you must call
# System.loadLibrary() and pass the name of the library defined here;
# for GameActivity/NativeActivity derived applications, the same library name must be
# used in the AndroidManifest.xml file.


target_include_directories(
        pjwrapper PRIVATE

        D:/CallerIDApp/pjproject-2.13.1/pjlib/include
        D:/CallerIDApp/pjproject-2.13.1/pjlib-util/include
        D:/CallerIDApp/pjproject-2.13.1/pjmedia/include
        D:/CallerIDApp/pjproject-2.13.1/pjnath/include
        D:/CallerIDApp/pjproject-2.13.1/pjsip/include
)


# Specifies libraries CMake should link to your target library. You
# can link libraries from various origins, such as libraries defined in this
# build script, prebuilt third-party libraries, or Android system libraries.
target_link_libraries(pjwrapper
        # List libraries link to the target library


        android
        log
        mediandk

        pjsua
        pjsipua
        pjsipsimple
        pjsip

        pjnath

        pjmedia_audiodev
        pjmedia_codec
        pjsdp
        pjmedia

        pjlibutil
        pj
)
