using UnityEngine;
using static UnityEngine.Mathf;

public static partial class Foundry
{
    static void Lever(Transform root)
    {
        var mechanism = root.gameObject.AddComponent<DispatchLever>();
        var p = new Part();
        p.Box(Y(.12f), V(1.38f,.23f,1.08f), Ink,.08f);
        p.Box(Y(.257f), V(1.31f,.119f,1.04f), Light,.052f);
        p.Box(Y(.46f), V(1.19f,.44f,.948f), Teal,.084f);
        p.Box(Y(.665f), V(1.26f,.102f,1), Gold,.046f);
        p.Box(Y(.718f), V(1.12f,.073f,.715f), Ink,.031f);
        foreach (int side in Both)
        {
            for(int j=-1;j<2;j++)
                p.Box(V(.39f*side,.46f+j*.074f,-.476f),V(.23f,.028f,.025f),Light,.008f);
            foreach(int k in Both)
                p.Disc(V(.522f*side,.74f,.379f*k),.052f,.073f,Light,8);
        }
        var pivot=Y(.831f);
        // Brass quadrant and enamel stop marks behind the moving arm.
        for(int i=-5;i<=5;i++)
        {
            var a=R(0,0,i*10);
            var b=R(0,0,(i+1)*10);
            var hub=pivot+V(0,0,.273f);
            if(i<5) {
                p.Tube(hub+a*Y(.54f),hub+b*Y(.54f),.079f,Gold);
                p.Tube(hub+a*Y(.438f),hub+b*Y(.438f),.049f,Ink);
            }
            p.Box(hub+a*Y(.564f)+V(0,0,-.074f),V(.043f,.114f,.035f),i%4==0?Cream:Bronze,.008f,a);
        }
        foreach(int s in Both)
            p.Tube(pivot+V(.483f*s,-.12f,.271f),pivot+V(.411f*s,.364f,.271f),.058f,Gold);
        p.Tube(pivot+V(0,0,-.49f),pivot+V(0,0,.39f),.252f,Bronze,.233f,24);
        p.Tube(pivot+V(0,0,-.505f),pivot+V(0,0,-.306f),.216f,Light,.211f,24);
        p.Tube(pivot+V(0,0,-.524f),pivot+V(0,0,-.491f),.163f,Ink,.163f,24);
        p.Box(pivot+V(0,0,-.542f),V(.18f,.18f,.064f),Jade,.017f,R(0,0,45));
        p.Save(root,"Lever - brass quadrant");

        var a1=new Part();
        a1.Tube(Y(.009f),Y(1.154f),.139f,Gold,.081f,16);
        a1.Disc(Y(.34f),.157f,.166f,Light);
        a1.Disc(Y(.873f),.109f,.155f,Ink);
        a1.Disc(Y(1.026f),.152f,.111f,Light);
        a1.Orb(Y(1.261f),Vector3.one*.552f,Red,n:24);
        a1.Orb(Y(1.298f),V(.542f,.501f,.542f),Coral,n:24);
        a1.Ring(Y(1.226f),.272f,.025f,Light);
        a1.Disc(Y(1.544f),.103f,.032f,Light,16);
        mechanism.arm=a1.Save(root,"Lever - geared handle",pivot);
        mechanism.arm.localRotation=R(0,0,39);
        mechanism.ratchet=root.gameObject.AddComponent<AudioSource>();
        mechanism.ratchet.clip=Asset<AudioClip>("World/Lever.wav");
        mechanism.ratchet.playOnAwake=false;
        var shade=new Part();
        shade.Occlusion(Y(.052f),1.27f,.986f);
        shade.Save(root,"Lever - shade",default,"Contact");
    }

    static void Trolley(Transform root)
    {
        var trolley=root.gameObject.AddComponent<LuggageTrolley>();
        var platform=new Part();
        var bags=new Part();
        var shade=new Part();
        var grip=new Part();
        platform.Box(Y(.346f),V(1.675f,.164f,1.316f),Ink,.074f);
        platform.Box(Y(.425f),V(1.656f,.093f,1.31f),Gold,.042f);
        platform.Box(Y(.492f),V(1.555f,.09f,1.238f),Teal,.04f);
        trolley.casters=new Transform[4];
        int i=0;
        foreach(int s in Both)
        {
            foreach(int j in Both)
            {
                var socket=V(s*.611f,.174f,j*.442f);
                var fork=Child(root,"Swivel "+i,socket);
                trolley.casters[i]=fork;
                var wheel=new Part();
                wheel.Tube(V(-.096f),V(.096f),.166f,Ink,-1,16);
                foreach(int face in Both){
                    wheel.Tube(V(.09f*face),V(.116f*face),.118f,Light,-1,16);
                    wheel.Box(V(.12f*face),V(.021f,.043f,.178f),Bronze);
                }
                wheel.Save(fork,"Trolley - wheel "+i++);
                platform.Disc(socket+Y(.099f),.126f,.107f,Bronze);
                shade.Occlusion(socket-Y(.12f),.301f,.279f);
                var rail=V(.768f*s,.473f,.519f*j);
                platform.Tube(rail,rail+Y(.855f),.046f,Light);
                platform.Disc(rail+Y(.075f),.072f,.138f,Bronze);
                platform.Orb(rail+Y(.855f),Vector3.one*.132f,Gold,n:10);
            }
            platform.Tube(V(.768f*s,1.328f,-.522f),V(.768f*s,1.328f,.522f),.048f,Light);
            platform.Tube(V(.768f*s,1.328f,-.302f),V(.768f*s,1.328f,.302f),.073f,Ink);
            platform.Tube(V(-.765f,.618f,.522f*s),V(.765f,.618f,.522f*s),.035f,Gold);
            grip.Tube(V(.768f*s,1.328f,-.292f),V(.768f*s,1.328f,.292f),.078f,Jade);
        }
        void Case(Vector3 p,Vector3 size,Color leather,Color bands)
        {
            bags.Box(p,size,leather,.082f);
            bags.Box(p+Y(.036f),V(size.x+.012f,.026f,size.z+.023f),Bronze,.011f);
            foreach(int s in Both){
                bags.Box(p+V(s*size.x*.31f),V(.082f,size.y+.039f,size.z+.034f),bands,.024f);
                bags.Box(p+V(s*size.x*.31f,.02f,-size.z/2-.022f),V(.117f,.105f,.047f),Light);
                bags.Tube(p+V(.114f*s,size.y/2,0),p+V(.114f*s,size.y/2+.102f,0),.035f,Gold);
            }
            bags.Tube(p+V(-.129f,size.y/2+.1f),p+V(.129f,size.y/2+.1f),.039f,Ink);
        }
        Case(Y(.753f),V(1.356f,.411f,.953f),C("AA432D"),Bronze);
        Case(V(-.174f,1.166f,-.021f),V(.976f,.361f,.778f),C("E47F5B"),Ink);
        bags.Box(V(.504f,1.272f,.057f),V(.31f,.571f,.784f),Cream,.059f);
        bags.Box(V(.504f,1.272f,.053f),V(.33f,.585f,.098f),Teal);
        bags.Box(V(-.143f,1.187f,-.424f),V(.22f,.153f,.024f),Cream,.007f,R(0,0,-12));
        bags.Box(V(-.142f,1.189f,-.444f),V(.092f,.092f,.018f),Teal,.006f,R(0,0,32));
        platform.Save(root,"Trolley - parcel rack");
        trolley.luggage=bags.Save(root,"Trolley - leather luggage");
        trolley.grip=grip.Save(root,"Trolley - grips").gameObject;
        trolley.grip.SetActive(false);
        shade.Occlusion(Y(.054f),1.348f,1.006f,.55f);
        shade.Save(root,"Trolley - shade",default,"Contact");
    }
}
