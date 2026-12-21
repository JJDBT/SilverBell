using System;
using System.Drawing;
using System.Collections.Generic;

internal static class BellLayoutTest
{
    private static int passed;
    private static int failed;

    private static Rectangle[] NoControls()
    {
        return new Rectangle[0];
    }

    private static string Format(Rectangle r)
    {
        return "(" + r.X + "," + r.Y + "," + r.Width + "," + r.Height + ")";
    }

    private static void Check(string name, Rectangle actual, Rectangle expected)
    {
        if (actual == expected)
        {
            passed++;
            Console.WriteLine("PASS " + name);
        }
        else
        {
            failed++;
            Console.WriteLine("FAIL " + name + ": expected " + Format(expected) + " actual " + Format(actual));
        }
    }

    private static void CheckTrue(string name, bool condition)
    {
        if (condition)
        {
            passed++;
            Console.WriteLine("PASS " + name);
        }
        else
        {
            failed++;
            Console.WriteLine("FAIL " + name);
        }
    }

    private static void TestNegativeScreen()
    {
        Rectangle window = new Rectangle(-1920, 0, 1920, 1080);
        Rectangle body = new Rectangle(-1900, 100, 1800, 900);
        Rectangle edit = new Rectangle(-1900, 100, 1800, 40);

        Rectangle plain = BellLayout.Place(window, body, edit, NoControls(), 32);
        Check("negative screen fallback to right of body", plain, new Rectangle(-94, 959, 32, 32));

        List<Rectangle> controls = new List<Rectangle>();
        controls.Add(new Rectangle(-200, 200, 40, 24));
        Rectangle withButton = BellLayout.Place(window, body, edit, controls, 32);
        Check("negative screen button aligns slot", withButton, new Rectangle(-138, 196, 32, 32));
        CheckTrue("negative screen slot inside window", withButton != Rectangle.Empty && window.Contains(withButton));
    }

    private static void TestInvalidInputs()
    {
        Rectangle window = new Rectangle(0, 0, 800, 600);
        Rectangle body = new Rectangle(10, 10, 780, 580);
        Rectangle edit = new Rectangle(10, 10, 780, 30);

        Check("size zero rejected", BellLayout.Place(window, body, edit, NoControls(), 0), Rectangle.Empty);
        Check("negative size rejected", BellLayout.Place(window, body, edit, NoControls(), -8), Rectangle.Empty);
        Check("empty body rejected", BellLayout.Place(window, Rectangle.Empty, edit, NoControls(), 32), Rectangle.Empty);
        Check("body outside window rejected", BellLayout.Place(window, new Rectangle(800, 0, 100, 100), edit, NoControls(), 32), Rectangle.Empty);
    }

    private static void TestTightSpace()
    {
        Rectangle smallWindow = new Rectangle(0, 0, 160, 160);
        Rectangle smallBody = new Rectangle(10, 10, 140, 140);
        Rectangle smallEdit = new Rectangle(10, 10, 140, 20);
        Check("tight window yields empty", BellLayout.Place(smallWindow, smallBody, smallEdit, NoControls(), 60), Rectangle.Empty);

        Rectangle headerWindow = new Rectangle(0, 0, 200, 200);
        Rectangle headerBody = new Rectangle(0, 0, 160, 200);
        Rectangle headerEdit = new Rectangle(0, 0, 160, 20);
        List<Rectangle> controls = new List<Rectangle>();
        controls.Add(new Rectangle(60, 30, 40, 24));
        Check("slot blocked by header yields empty", BellLayout.Place(headerWindow, headerBody, headerEdit, controls, 48), Rectangle.Empty);
    }

    private static void TestToolbarCollision()
    {
        Rectangle window = new Rectangle(0, 0, 800, 600);
        Rectangle body = new Rectangle(0, 0, 800, 600);
        Rectangle edit = new Rectangle(0, 0, 800, 30);
        List<Rectangle> controls = new List<Rectangle>();
        controls.Add(new Rectangle(730, 40, 40, 24));

        Rectangle result = BellLayout.Place(window, body, edit, controls, 32);
        Check("toolbar button shifts slot left", result, new Rectangle(692, 36, 32, 32));
        CheckTrue("shifted slot avoids button", !Rectangle.Inflate(result, 6, 3).IntersectsWith(controls[0]));
    }

    private static void TestToolbarCascade()
    {
        Rectangle window = new Rectangle(0, 0, 800, 600);
        Rectangle body = new Rectangle(300, 0, 500, 600);
        Rectangle edit = new Rectangle(300, 0, 500, 30);
        List<Rectangle> controls = new List<Rectangle>();
        controls.Add(new Rectangle(730, 40, 40, 24));
        controls.Add(new Rectangle(660, 40, 40, 24));
        controls.Add(new Rectangle(580, 40, 40, 24));

        Rectangle result = BellLayout.Place(window, body, edit, controls, 32);
        Check("toolbar cascade past midpoint falls back to empty", result, Rectangle.Empty);
    }

    private static void TestResize()
    {
        Rectangle edit = new Rectangle(20, 20, 900, 40);
        List<Rectangle> controls = new List<Rectangle>();
        controls.Add(new Rectangle(860, 80, 40, 24));

        Rectangle wideWindow = new Rectangle(0, 0, 1000, 700);
        Rectangle wideBody = new Rectangle(20, 20, 900, 640);
        Rectangle wide = BellLayout.Place(wideWindow, wideBody, edit, controls, 32);
        Check("wide layout avoids toolbar", wide, new Rectangle(822, 76, 32, 32));

        Rectangle mediumWindow = new Rectangle(0, 0, 600, 500);
        Rectangle mediumBody = new Rectangle(20, 20, 500, 400);
        Rectangle mediumEdit = new Rectangle(20, 20, 500, 40);
        Rectangle medium = BellLayout.Place(mediumWindow, mediumBody, mediumEdit, controls, 32);
        Check("medium layout tracks resized body", medium, new Rectangle(482, 76, 32, 32));

        Rectangle narrowWindow = new Rectangle(0, 0, 500, 500);
        Rectangle narrowBody = new Rectangle(20, 20, 400, 400);
        Rectangle narrowEdit = new Rectangle(20, 20, 400, 40);
        Rectangle narrow = BellLayout.Place(narrowWindow, narrowBody, narrowEdit, controls, 32);
        Check("narrow layout tracks resized body", narrow, new Rectangle(382, 76, 32, 32));
        CheckTrue("resize stays inside window", narrow != Rectangle.Empty && narrowWindow.Contains(narrow));
        CheckTrue("resize stays inside body", narrowBody.Contains(narrow));
    }

    private static int Main()
    {
        var row = new Rectangle[] {
            new Rectangle(-1292,1223,25,24), new Rectangle(-1262,1214,168,42),
            new Rectangle(-1082,1214,42,42), new Rectangle(-1028,1214,42,42)
        };
        Check("composer at 150% with status icon", BellLayout.Place(
            new Rectangle(-2695,143,2337,1149), new Rectangle(-2078,1121,1104,147),
            new Rectangle(-2060,1142,1068,60),row,39),new Rectangle(-1338,1216,39,39));
        TestNegativeScreen();
        TestInvalidInputs();
        TestTightSpace();
        TestToolbarCollision();
        TestToolbarCascade();
        TestResize();

        Console.WriteLine("TOTAL passed=" + passed + " failed=" + failed);
        return failed == 0 ? 0 : 1;
    }
}
