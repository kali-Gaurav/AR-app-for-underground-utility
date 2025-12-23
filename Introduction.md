### **1. Introduction**

In modern construction, infrastructure management, and facility maintenance, access to precise information about concealed building elements—such as underground utilities, in-wall wiring, and complex piping systems—is paramount. Traditional methods often rely on outdated blueprints, invasive inspections, or educated guesswork, leading to inefficiencies, increased costs, and potential safety hazards. The digital transformation of these sectors demands innovative solutions that can bridge the gap between digital models and the physical reality, especially for hidden components.

*   **1.1. Background and Motivation**
    The increasing complexity of building infrastructure necessitates advanced visualization tools. Building Information Modeling (BIM) has revolutionized design and construction planning, but its utility often diminishes when confronting existing structures or during maintenance operations where physical access to components is limited. Augmented Reality (AR) offers a powerful means to bring BIM data directly into the field, overlaying digital information onto the real world. However, achieving precise, markerless alignment of these digital models, particularly for underground or in-wall features, remains a significant challenge. Our motivation stems from the need to develop a robust, markerless AR solution that provides an "XR ray vision" capability, allowing users to accurately perceive hidden utilities without physical excavation or disruption.

*   **1.2. Problem Statement**
    The primary problem addressed by this research is the lack of a highly accurate, markerless Augmented Reality system capable of projecting and aligning complex 3D BIM models onto physical building structures with sufficient precision to visualize concealed underground utilities and in-wall infrastructure. Existing AR solutions often struggle with maintaining centimeter-level accuracy over large areas or in dynamic outdoor environments, frequently relying on physical markers or less precise GPS-based methods, which are inadequate for intricate utility mapping.

*   **1.3. Research Questions / Objectives**
    This project aims to answer the following research questions and achieve the stated objectives:
    *   How can a markerless AR system achieve centimeter-level accuracy for aligning 3D BIM models with real-world building structures, particularly for visualizing hidden underground and in-wall utilities?
    *   What combination of geospatial data, AR tracking, and custom alignment algorithms is most effective for robust, real-time BIM model projection in outdoor and indoor transition environments?
    *   Can an AR application provide an intuitive "XR ray vision" experience that allows users to selectively view concealed infrastructure layers within a physical building or site?

    **Objectives:**
    1.  Develop a markerless Augmented Reality application capable of accurately superimposing 3D BIM models onto physical buildings and their surrounding environments.
    2.  Implement a geospatial alignment system, leveraging FLX technology and survey points, to achieve precise spatial registration between the digital model and the real world.
    3.  Integrate features for visualizing hidden infrastructure (e.g., pipes, wiring, manholes) through an "XR ray vision" capability with adjustable transparency and layer visibility.
    4.  Evaluate the accuracy, performance, and user experience of the AR application in demonstrating the precise location of concealed utilities.

*   **1.4. Scope of the Project**
    This project focuses on developing a prototype AR application for Android and iOS platforms, utilizing Unity, ARCore/ARFoundation, and FLX technology for geospatial alignment. The scope includes the accurate alignment and visualization of a pre-processed 3D BIM model of a specific building, with emphasis on demonstrating concealed underground utilities and in-wall elements. It covers the development of core AR functionalities, geospatial coordinate transformation, and user interaction for model manipulation and visibility control. The project primarily addresses outdoor and localized indoor AR experiences, with future work exploring broader scalability and multi-user features.

*   **1.5. Report Structure**
    The remainder of this report is organized as follows: Section 2 provides a comprehensive literature review of relevant AR, BIM, and geospatial technologies. Section 3 details the methodology, including system architecture, data preparation, and the application development process. Section 4 presents the in-depth implementation details of the AR application's core components. Section 5 discusses the results obtained from functional validation and user experience evaluation. Finally, Section 6 concludes the report with a summary of findings, contributions, limitations, and potential avenues for future work.

**[Space for an introductory image or video demonstrating the "XR ray vision" of hidden utilities in action]**
*Figure 1: Conceptual illustration of AR providing "XR ray vision" into a building's hidden infrastructure.*